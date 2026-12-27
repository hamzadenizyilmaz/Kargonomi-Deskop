import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useCallback, useEffect, useRef, useState } from 'react';
import { useBlocker, useNavigate, useParams, useSearchParams } from 'react-router';
import type { DraftView, PartyInput, ShipmentPreview } from '../lib/contracts';
import { useAction } from '../lib/action';
import { call } from '../lib/bridge';
import { empty, fold, formatDateTime, formatDecimal, formatPhone } from '../lib/format';
import { keys, useAppData, useStates, useWarehouses } from '../lib/queries';
import { emptyShipment, fromInput, fromShipment, toInput, type Place, type ShipmentValues } from '../shipments/formModel';
import { ShipmentForm } from '../shipments/ShipmentForm';
import { Button, IconButton } from '../ui/controls';
import { Confirm, Dialog, ErrorView, Loading, Notice } from '../ui/feedback';
import { Facts, Page, Section } from '../ui/Page';
import { useToast } from '../ui/toast';

const draftDelayMs = 1000;

const partyFacts = (party: PartyInput, place: string | null) =>
  [
    ['Ad', party.name ?? empty],
    ['Telefon', formatPhone(party.phone)],
    ['Adres', party.address ?? empty],
    ['İl / İlçe', place ?? empty],
  ] as const;

function PreviewDialog({ preview, busy, error, onConfirm, onClose }: { preview: ShipmentPreview; busy: boolean; error: unknown; onConfirm: () => void; onClose: () => void }) {
  const warehouses = useWarehouses();
  const { shipment } = preview;
  return (
    <Dialog title="Gönderi Özeti" onClose={onClose} locked={busy} wide>
      <div className="dialog-body columns">
        <Section title="Gönderici">
          {shipment.sender ? <Facts items={partyFacts(shipment.sender, preview.senderPlace)} /> : <Facts items={[['Depo', warehouses.data?.items.find((item) => item.id === shipment.warehouseId)?.name ?? shipment.warehouseId]]} />}
        </Section>
        <Section title="Alıcı">
          <Facts items={partyFacts(shipment.buyer ?? {}, preview.buyerPlace)} />
        </Section>
        <Section title="Paketler">
          <Facts items={[['Paket sayısı', preview.packageCount], ['Toplam desi', formatDecimal(preview.totalDesi)]]} />
        </Section>
        {error !== null && <ErrorView error={error} />}
      </div>
      <footer>
        <Button onClick={onClose} disabled={busy}>
          Geri Dön
        </Button>
        <Button kind="primary" icon="save" busy={busy} onClick={onConfirm}>
          Gönderi Oluştur
        </Button>
      </footer>
    </Dialog>
  );
}

function NewShipment({ draft, onReset }: { draft: DraftView | null; onReset: () => void }) {
  const [params] = useSearchParams();
  const { settings } = useAppData();
  const navigate = useNavigate();
  const client = useQueryClient();
  const show = useToast();
  // Tekrar gönderimde aynı anahtar kullanılır.
  const [clientKey] = useState(() => draft?.clientKey ?? crypto.randomUUID());
  const [initial] = useState(() => (draft ? fromInput(draft.shipment) : emptyShipment(Number(params.get('warehouse')) || settings.defaultWarehouseId)));
  // Çift tıklama ikinci gönderi oluşturmasın.
  const created = useRef(false);
  const timer = useRef<ReturnType<typeof setTimeout>>(undefined);
  const latest = useRef<ShipmentValues | null>(null);

  const saveDraft = useCallback(() => {
    clearTimeout(timer.current);
    // Hatayı C# günlüğe yazar.
    if (latest.current) call('draft.save', { clientKey, shipment: toInput(latest.current) }).catch(() => undefined);
    latest.current = null;
  }, [clientKey]);
  const schedule = useCallback(
    (values: ShipmentValues) => {
      latest.current = values;
      clearTimeout(timer.current);
      timer.current = setTimeout(saveDraft, draftDelayMs);
    },
    [saveDraft],
  );
  useEffect(() => saveDraft, [saveDraft]);

  const discard = async () => {
    clearTimeout(timer.current);
    latest.current = null;
    await call('draft.clear');
  };
  const preview = useAction({ mutationFn: (values: ShipmentValues) => call('shipments.preview', toInput(values)) });
  const create = useAction({
    mutationFn: (data: ShipmentPreview) => call('shipments.create', { clientKey, shipment: data.shipment }),
    onSuccess: async (shipment) => {
      created.current = true;
      await discard().catch(() => undefined);
      show('Gönderi oluşturuldu.');
      await navigate(`/shipments/${shipment.id}`, { replace: true });
      await client.invalidateQueries({ queryKey: keys.shipments });
    },
    onError: () => void client.invalidateQueries({ queryKey: keys.pending }),
  });
  const reset = useAction({ mutationFn: discard, onSuccess: onReset });

  return (
    <>
      {draft && <Notice kind="info">Taslak yüklendi ({formatDateTime(draft.savedAt)}).</Notice>}
      <ShipmentForm
        defaultValues={initial}
        error={preview.error}
        busy={preview.isPending}
        submitLabel="Devam"
        onSubmit={(values) => {
          create.reset();
          preview.mutate(values);
        }}
        onValuesChange={schedule}
        extraActions={
          <Button icon="clear" busy={reset.isPending} onClick={() => reset.mutate()}>
            Formu Temizle
          </Button>
        }
      />
      {preview.data && (
        <PreviewDialog
          preview={preview.data}
          busy={create.isPending}
          error={create.error}
          onConfirm={() => {
            if (!created.current) create.mutate(preview.data);
          }}
          onClose={() => preview.reset()}
        />
      )}
    </>
  );
}

export function NewShipmentPage() {
  const [version, setVersion] = useState(0);
  const { data, isPending, refetch } = useQuery({ queryKey: keys.draft, queryFn: ({ signal }) => call('draft.get', undefined, signal), staleTime: 0, gcTime: 0 });
  return (
    <Page title="Yeni Gönderi">
      {isPending ? (
        <Loading />
      ) : (
        <NewShipment
          key={version}
          draft={data ?? null}
          onReset={() => {
            void refetch().then(() => setVersion((value) => value + 1));
          }}
        />
      )}
    </Page>
  );
}

async function resolvePlace(state: string | null | undefined, city: string | null | undefined, states: readonly { id: number; name: string }[], signal: AbortSignal): Promise<Place> {
  const stateId = states.find((item) => fold(item.name) === fold(state ?? ''))?.id ?? null;
  if (stateId === null) return { stateId: null, cityId: null };
  const cities = await call('locations.cities', { stateId, refresh: false }, signal);
  return { stateId, cityId: cities.items.find((item) => fold(item.name) === fold(city ?? ''))?.id ?? null };
}

function EditShipment({ id, initial }: { id: number; initial: ShipmentValues }) {
  const navigate = useNavigate();
  const client = useQueryClient();
  const show = useToast();
  const [dirty, setDirty] = useState(false);
  const saved = useRef(false);
  const blocker = useBlocker(({ currentLocation, nextLocation }) => dirty && !saved.current && currentLocation.pathname !== nextLocation.pathname);
  const update = useAction({
    mutationFn: (values: ShipmentValues) => call('shipments.update', { id, shipment: toInput(values) }),
    onSuccess: async () => {
      saved.current = true;
      show('Gönderi güncellendi.');
      await navigate(`/shipments/${id}`, { replace: true });
      await client.invalidateQueries({ queryKey: keys.shipments });
    },
  });
  return (
    <>
      <ShipmentForm defaultValues={initial} error={update.error} busy={update.isPending} submitLabel="Güncelle" onSubmit={(values) => update.mutate(values)} onDirtyChange={setDirty} />
      {blocker.state === 'blocked' && (
        <Confirm title="Değişiklikler Kaydedilmedi" message="Sayfadan çıkarsanız değişiklikler kaybolur." confirmLabel="Çık" danger busy={false} error={null} onConfirm={() => blocker.proceed()} onClose={() => blocker.reset()} />
      )}
    </>
  );
}

export function EditShipmentPage() {
  const id = Number(useParams().id);
  const navigate = useNavigate();
  const states = useStates();
  const list = states.data?.items;
  const { data, error, refetch } = useQuery({
    queryKey: ['shipments', 'edit', id],
    enabled: list !== undefined,
    staleTime: 0,
    gcTime: 0,
    queryFn: async ({ signal }) => {
      const shipment = await call('shipments.get', { id }, signal);
      const known = list ?? [];
      const [sender, buyer] = await Promise.all([
        shipment.warehouse ? { stateId: null, cityId: null } : resolvePlace(shipment.sender?.state, shipment.sender?.city, known, signal),
        resolvePlace(shipment.buyer?.state, shipment.buyer?.city, known, signal),
      ]);
      return { shipment, values: fromShipment(shipment, sender, buyer) };
    },
  });
  const failure = states.error ?? error;
  return (
    <Page title={`Gönderi ${id} - Düzenle`} actions={<IconButton icon="back" label="Gönderiye dön" onClick={() => void navigate(`/shipments/${id}`)} />}>
      {failure && <ErrorView error={failure} onRetry={() => void (states.error ? states.refetch() : refetch())} />}
      {!data && !failure && <Loading />}
      {data && !data.shipment.actions.edit && <Notice kind="warning">Gönderi durumu düzenlemeye uygun değil.</Notice>}
      {data?.shipment.actions.edit && <EditShipment id={id} initial={data.values} />}
    </Page>
  );
}
