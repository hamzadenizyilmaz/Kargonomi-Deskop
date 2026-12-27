import type { ReactNode } from 'react';
import { Link, useNavigate } from 'react-router';
import type { Shipment, ShipmentSort } from '../lib/contracts';
import { empty, formatDate, formatDateTime, formatMoney } from '../lib/format';
import { Icon, IconButton } from '../ui/controls';
import { Empty, StatusTag } from '../ui/feedback';

export interface Sorting {
  sort: ShipmentSort;
  descending: boolean;
  onSort: (sort: ShipmentSort) => void;
}

interface Selection {
  ids: ReadonlySet<number>;
  onChange: (ids: ReadonlySet<number>) => void;
}

interface ShipmentTableProps {
  items: readonly Shipment[];
  sorting?: Sorting;
  selection?: Selection;
  compact?: boolean;
}

function SortHeader({ column, sorting, className, children }: { column: ShipmentSort; sorting: Sorting | undefined; className?: string; children: ReactNode }) {
  if (!sorting) return <th className={className}>{children}</th>;
  const active = sorting.sort === column;
  return (
    <th className={className} aria-sort={active ? (sorting.descending ? 'descending' : 'ascending') : 'none'}>
      <button type="button" onClick={() => sorting.onSort(column)}>
        {children}
        {active && <Icon name={sorting.descending ? 'descending' : 'ascending'} />}
      </button>
    </th>
  );
}

export function ShipmentTable({ items, sorting, selection, compact = false }: ShipmentTableProps) {
  const navigate = useNavigate();
  if (items.length === 0) return <Empty message="Gönderi bulunamadı." />;
  const allSelected = selection !== undefined && items.every((item) => selection.ids.has(item.id));
  const toggle = (id: number) => {
    if (!selection) return;
    const next = new Set(selection.ids);
    if (!next.delete(id)) next.add(id);
    selection.onChange(next);
  };
  return (
    <div className="table-scroll">
      <table className="table">
        <thead>
          <tr>
            {selection && (
              <th className="cell-check">
                <input type="checkbox" aria-label="Sayfadaki tüm gönderileri seç" checked={allSelected} onChange={() => selection.onChange(allSelected ? new Set() : new Set(items.map((item) => item.id)))} />
              </th>
            )}
            <SortHeader column="id" sorting={sorting}>No</SortHeader>
            <SortHeader column="buyer" sorting={sorting}>Alıcı</SortHeader>
            <SortHeader column="status" sorting={sorting}>Durum</SortHeader>
            {!compact && (
              <>
                <SortHeader column="carrier" sorting={sorting}>Kargo firması</SortHeader>
                <th className="hide-small">Takip no</th>
                <th className="hide-medium">Depo</th>
                <SortHeader column="price" sorting={sorting} className="number">Fiyat</SortHeader>
              </>
            )}
            <SortHeader column="created" sorting={sorting}>Tarih</SortHeader>
            {!compact && (
              <th>
                <span className="visually-hidden">İşlemler</span>
              </th>
            )}
          </tr>
        </thead>
        <tbody>
          {items.map((item) => (
            <tr key={item.id} className={selection?.ids.has(item.id) ? 'selected' : undefined}>
              {selection && (
                <td className="cell-check">
                  <input type="checkbox" aria-label={`${item.id} numaralı gönderiyi seç`} checked={selection.ids.has(item.id)} onChange={() => toggle(item.id)} />
                </td>
              )}
              <td>
                <Link to={`/shipments/${item.id}`}>{item.id}</Link>
              </td>
              <td className="cell-text" title={item.buyerName ?? undefined}>{item.buyerName ?? empty}</td>
              <td>
                <StatusTag group={item.statusGroup} label={item.statusLabel} />
              </td>
              {!compact && (
                <>
                  <td>{item.carrierName ?? empty}</td>
                  <td className="hide-small mono">{item.trackingCode ?? empty}</td>
                  <td className="hide-medium cell-text">{item.warehouse?.name ?? empty}</td>
                  <td className="number" title={item.realPrice === null && item.estimatedPrice !== null ? 'Tahmini' : undefined}>
                    {item.realPrice === null && item.estimatedPrice !== null && <span className="muted">Tahmini </span>}
                    {formatMoney(item.realPrice ?? item.estimatedPrice)}
                  </td>
                </>
              )}
              <td title={formatDateTime(item.createdAt)}>{formatDate(item.createdAt)}</td>
              {!compact && (
                <td className="cell-actions">
                  <IconButton icon="edit" label="Düzenle" disabled={!item.actions.edit} onClick={() => void navigate(`/shipments/${item.id}/edit`)} />
                  <IconButton icon="pricing" label="Fiyat Karşılaştır" disabled={!item.actions.price} onClick={() => void navigate(`/pricing/${item.id}`)} />
                  <IconButton icon="barcode" label="Barkod" disabled={!item.actions.barcode} onClick={() => void navigate(`/barcode/${item.id}`)} />
                </td>
              )}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
