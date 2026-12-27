import { useQueryClient } from '@tanstack/react-query';
import { useEffect, useState } from 'react';
import { useNavigate, useSearchParams } from 'react-router';
import type { ExportFormat, QueryScope, ScanProgress, ShipmentQuery, ShipmentSort } from '../lib/contracts';
import { useAction } from '../lib/action';
import { call, subscribe } from '../lib/bridge';
import { formatCount, formatDateTime } from '../lib/format';
import { keys, useAppData, useShipments, useWarehouses } from '../lib/queries';
import { PrintDialog } from '../shipments/PrintDialog';
import { ShipmentTable } from '../shipments/ShipmentTable';
import { Button, IconButton } from '../ui/controls';
import { ErrorView, Loading } from '../ui/feedback';
import { Page } from '../ui/Page';
import { useErrorToast, useToast } from '../ui/toast';

const sorts: readonly ShipmentSort[] = ['created', 'id', 'buyer', 'status', 'carrier', 'price'];
const searchDelayMs = 300;

function readQuery(params: URLSearchParams): ShipmentQuery {
  const sort = params.get('sort') as ShipmentSort | null;
  const page = Number(params.get('page'));
  const warehouse = Number(params.get('warehouse'));
  return {
    scope: params.get('scope') === 'all' ? 'all' : 'page',
    page: Number.isSafeInteger(page) && page > 0 ? page : 1,
    search: params.get('search'),
    status: params.get('status'),
    carrier: params.get('carrier'),
    warehouseId: Number.isSafeInteger(warehouse) && warehouse > 0 ? warehouse : null,
    from: params.get('from'),
    to: params.get('to'),
    sort: sort !== null && sorts.includes(sort) ? sort : 'created',
    descending: params.get('order') !== 'asc',
  };
}

function useScanProgress(): ScanProgress | null {
  const [progress, setProgress] = useState<ScanProgress | null>(null);
  useEffect(() => subscribe('shipments.scanProgress', (next) => setProgress(next.page >= next.lastPage ? null : next)), []);
  return progress;
}

export function ShipmentsPage() {
  const [params, setParams] = useSearchParams();
  const query = readQuery(params);
  const { statuses } = useAppData();
  const warehouses = useWarehouses();
  const client = useQueryClient();
  const navigate = useNavigate();
  const show = useToast();
  const showError = useErrorToast();
  const progress = useScanProgress();
  const [search, setSearch] = useState(query.search ?? '');
  const [selected, setSelected] = useState<ReadonlySet<number>>(new Set());
  const [printing, setPrinting] = useState(false);
  const { data, error, isFetching, isPlaceholderData, refetch } = useShipments(query);

  const change = (values: Record<string, string | null>) => {
    setSelected(new Set());
    setParams((current) => {
      const next = new URLSearchParams(current);
      if (!('page' in values)) next.delete('page');
      for (const [name, value] of Object.entries(values)) {
        if (value) next.set(name, value);
        else next.delete(name);
      }
      return next;
    }, { replace: true });
  };

  useEffect(() => {
    if (search.trim() === (query.search ?? '')) return undefined;
    const timer = setTimeout(() => change({ search: search.trim() || null }), searchDelayMs);
    return () => clearTimeout(timer);
  });

  const scan = useAction({ mutationFn: () => call('shipments.scan'), onSuccess: () => client.invalidateQueries({ queryKey: keys.shipments }), onError: showError });
  const exporting = useAction({
    mutationFn: (format: ExportFormat) => call('shipments.export', { format, query }),
    onSuccess: (result) => {
      if (result.saved) show(`${result.fileName ?? 'Dosya'} kaydedildi.`);
    },
    onError: showError,
  });
  const refresh = () => {
    if (query.scope === 'all') scan.mutate();
    else void refetch();
  };
  const filtered = [query.search, query.status, query.carrier, query.warehouseId, query.from, query.to].some((value) => value !== null);
  const clear = () => {
    setSearch('');
    change({ search: null, status: null, carrier: null, warehouse: null, from: null, to: null });
  };
  const scopes: readonly (readonly [QueryScope, string])[] = [['page', 'Bu sayfa'], ['all', 'Tüm kayıtlar']];
  const printable = data?.items.filter((item) => selected.has(item.id) && item.actions.barcode).map((item) => item.id) ?? [];

  return (
    <Page
      title="Gönderiler"
      actions={
        <>
          {selected.size > 0 && (
            <Button icon="print" disabled={printable.length === 0} onClick={() => setPrinting(true)}>
              Barkod Yazdır ({printable.length})
            </Button>
          )}
          <IconButton icon="csv" label="CSV Dışa Aktar" busy={exporting.isPending && exporting.variables === 'csv'} disabled={!data || exporting.isPending} onClick={() => exporting.mutate('csv')} />
          <IconButton icon="excel" label="Excel Dışa Aktar" busy={exporting.isPending && exporting.variables === 'xlsx'} disabled={!data || exporting.isPending} onClick={() => exporting.mutate('xlsx')} />
          <IconButton icon="refresh" label="Yenile" busy={isFetching || scan.isPending} onClick={refresh} />
          <Button kind="primary" icon="add" onClick={() => void navigate('/new')}>
            Yeni Gönderi
          </Button>
        </>
      }
    >
      <div className="filters" role="search">
        <div className="segmented" role="group" aria-label="Arama kapsamı">
          {scopes.map(([scope, label]) => (
            <button key={scope} type="button" aria-pressed={query.scope === scope} onClick={() => change({ scope: scope === 'all' ? scope : null })}>
              {label}
            </button>
          ))}
        </div>
        <input type="search" className="input" placeholder="Ara" aria-label="No, alıcı, takip no veya sipariş no ara" title="No, alıcı, takip no veya sipariş no" value={search} onChange={(event) => setSearch(event.target.value)} />
        <select className="input" aria-label="Durum" value={query.status ?? ''} onChange={(event) => change({ status: event.target.value })}>
          <option value="">Tüm durumlar</option>
          {statuses.map((status) => (
            <option key={status.code} value={status.code}>{status.label}</option>
          ))}
        </select>
        <select className="input" aria-label="Kargo firması" value={query.carrier ?? ''} onChange={(event) => change({ carrier: event.target.value })}>
          <option value="">Tüm firmalar</option>
          {[...new Set([...(query.carrier ? [query.carrier] : []), ...(data?.carriers ?? [])])].map((carrier) => (
            <option key={carrier}>{carrier}</option>
          ))}
        </select>
        <select className="input" aria-label="Depo" value={query.warehouseId ?? ''} onChange={(event) => change({ warehouse: event.target.value })}>
          <option value="">Tüm depolar</option>
          {warehouses.data?.items.map((warehouse) => (
            <option key={warehouse.id} value={warehouse.id}>{warehouse.name}</option>
          ))}
        </select>
        <input type="date" className="input" aria-label="Başlangıç tarihi" max={query.to ?? undefined} value={query.from ?? ''} onChange={(event) => change({ from: event.target.value })} />
        <input type="date" className="input" aria-label="Bitiş tarihi" min={query.from ?? undefined} value={query.to ?? ''} onChange={(event) => change({ to: event.target.value })} />
        {filtered && (
          <Button icon="clearFilter" onClick={clear}>
            Temizle
          </Button>
        )}
      </div>
      {progress && (
        <p className="muted" role="status">
          Kayıtlar taranıyor: {progress.page} / {progress.lastPage} sayfa, {formatCount(progress.loaded)} kayıt
        </p>
      )}
      {error && <ErrorView error={error} onRetry={() => void refetch()} />}
      {!data && !error && !progress && <Loading />}
      {data && (
        <div aria-busy={isPlaceholderData} className={isPlaceholderData ? 'stale' : undefined}>
          <ShipmentTable
            items={data.items}
            selection={{ ids: selected, onChange: setSelected }}
            sorting={{
              sort: query.sort,
              descending: query.descending,
              onSort: (sort) => change({ sort, order: query.sort === sort && query.descending ? 'asc' : null }),
            }}
          />
          <div className="pager">
            <span>
              {data.scope === 'page' ? `Bu sayfada ${formatCount(data.matched)} kayıt` : `${formatCount(data.matched)} kayıt`} - Toplam {formatCount(data.total)}
              {data.scope === 'all' && ` - ${formatDateTime(data.asOf)}`}
            </span>
            <IconButton icon="previous" label="Önceki sayfa" disabled={data.page <= 1 || isPlaceholderData} onClick={() => change({ page: String(data.page - 1) })} />
            <span>
              {formatCount(data.page)} / {formatCount(data.lastPage)}
            </span>
            <IconButton icon="next" label="Sonraki sayfa" disabled={data.page >= data.lastPage || isPlaceholderData} onClick={() => change({ page: String(data.page + 1) })} />
          </div>
        </div>
      )}
      {printing && <PrintDialog shipmentIds={printable} options={null} onClose={() => setPrinting(false)} />}
    </Page>
  );
}
