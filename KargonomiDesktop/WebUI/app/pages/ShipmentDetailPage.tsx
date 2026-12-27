import { useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { useNavigate, useParams } from 'react-router';
import type { Party, Shipment } from '../lib/contracts';
import { useAction } from '../lib/action';
import { call } from '../lib/bridge';
import { empty, formatDateTime, formatDecimal, formatMoney, formatPhone } from '../lib/format';
import { keys, useShipment } from '../lib/queries';
import { Button, IconButton } from '../ui/controls';
import { Confirm, Empty, ErrorView, Loading, StatusTag } from '../ui/feedback';
import { Facts, Page, Section } from '../ui/Page';
import { useErrorToast, useToast } from '../ui/toast';

function partyFacts(party: Party) {
  return [
    ['Ad', party.name ?? empty],
    ['Telefon', [party.phone, party.phone2].filter(Boolean).map(formatPhone).join(', ') || empty],
    ['E-posta', party.email ?? empty],
    ['Adres', party.address ?? empty],
    ['İl / İlçe', [party.state, party.city].filter(Boolean).join(' / ') || empty],
    ['Vergi / TC no', party.taxNumber ?? empty],
    ['Vergi dairesi', party.taxPlace ?? empty],
  ] as const;
}

function timeFacts(shipment: Shipment) {
  const times = [
    ['Oluşturulma', shipment.createdAt],
    ['Kargo kaydı', shipment.carrierCreatedAt],
    ['Kargoya teslim', shipment.handedOverAt],
    ['Alıcıya teslim', shipment.deliveredAt],
    ['Güncellenme', shipment.updatedAt],
  ] as const;
  return times.filter(([, value]) => value !== null).map(([label, value]) => [label, formatDateTime(value)] as const);
}

type Action = 'cancel' | 'delete';

function ActionDialog({ action, id, onClose }: { action: Action; id: number; onClose: () => void }) {
  const client = useQueryClient();
  const navigate = useNavigate();
  const show = useToast();
  const mutation = useAction({
    mutationFn: async () => (action === 'cancel' ? (await call('shipments.cancel', { id })).message : ((await call('shipments.delete', { id })), 'Gönderi silindi.')),
    onSuccess: async (message) => {
      show(message);
      if (action === 'delete') await navigate('/shipments', { replace: true });
      else onClose();
      if (action === 'delete') client.removeQueries({ queryKey: keys.shipment(id) });
      await client.invalidateQueries({ queryKey: keys.shipments });
    },
  });
  return (
    <Confirm
      title={action === 'cancel' ? 'Gönderiyi İptal Et' : 'Gönderiyi Sil'}
      message={action === 'cancel' ? `${id} numaralı gönderi için iptal talebi gönderilecek. Talebin sonuçlanması 36 saati bulabilir.` : `${id} numaralı gönderi kalıcı olarak silinecek.`}
      confirmLabel={action === 'cancel' ? 'İptal Talebi Gönder' : 'Sil'}
      danger
      busy={mutation.isPending}
      error={mutation.error}
      onConfirm={() => mutation.mutate()}
      onClose={onClose}
    />
  );
}

export function ShipmentDetailPage() {
  const id = Number(useParams().id);
  const navigate = useNavigate();
  const show = useToast();
  const showError = useErrorToast();
  const [action, setAction] = useState<Action | null>(null);
  const { data, error, isFetching, refetch } = useShipment(id);
  const copy = useAction({ mutationFn: (text: string) => call('app.copy', { text }), onSuccess: () => show('Kopyalandı.'), onError: showError });

  return (
    <Page
      title={`Gönderi ${id}`}
      actions={
        <>
          <IconButton icon="back" label="Gönderilere dön" onClick={() => void navigate('/shipments')} />
          <IconButton icon="refresh" label="Yenile" busy={isFetching} onClick={() => void refetch()} />
          {data && (
            <>
              <Button icon="edit" disabled={!data.actions.edit} onClick={() => void navigate(`/shipments/${id}/edit`)}>Düzenle</Button>
              <Button icon="pricing" disabled={!data.actions.price} onClick={() => void navigate(`/pricing/${id}`)}>Fiyat Karşılaştır</Button>
              <Button icon="barcode" disabled={!data.actions.barcode} onClick={() => void navigate(`/barcode/${id}`)}>Barkod</Button>
              <Button icon="cancel" disabled={!data.actions.cancel} title={data.actions.cancel ? undefined : 'Yalnızca İşleme Hazır gönderiler iptal edilebilir.'} onClick={() => setAction('cancel')}>İptal</Button>
              <Button kind="danger" icon="delete" disabled={!data.actions.delete} onClick={() => setAction('delete')}>Sil</Button>
            </>
          )}
        </>
      }
    >
      {error && <ErrorView error={error} onRetry={() => void refetch()} />}
      {!data && !error && <Loading />}
      {data && (
        <div className="columns columns-detail">
          <Section title="Gönderi">
            <Facts
              items={[
                ['Durum', <StatusTag key="status" group={data.statusGroup} label={data.statusLabel} />],
                ['Kargo firması', data.carrierName ?? empty],
                [
                  'Takip no',
                  data.trackingCode ? (
                    <span key="tracking" className="inline mono">
                      {data.trackingCode}
                      <IconButton icon="copy" label="Takip numarasını kopyala" onClick={() => copy.mutate(data.trackingCode ?? '')} />
                    </span>
                  ) : empty,
                ],
                ['Kargo barkodu', data.carrierBarcode ?? empty],
                ['Kargo sipariş no', data.carrierOrderId ?? empty],
                ['Sipariş no', data.ecommerceOrderNo ?? empty],
                ['Sipariş barkodu', data.orderBarcode ?? empty],
                ['Satış kanalı', data.ecommerceProvider ?? empty],
              ]}
            />
          </Section>
          <Section title="Fiyat">
            <Facts
              items={[
                ['Tahmini', formatMoney(data.estimatedPrice)],
                ['Kesinleşen', formatMoney(data.realPrice)],
                ['Ek ücret', formatMoney(data.extraPrice)],
                ['Fark', formatMoney(data.priceDifference)],
              ]}
            />
          </Section>
          <Section title="Alıcı">{data.buyer ? <Facts items={partyFacts(data.buyer)} /> : <Facts items={[['Ad', data.buyerName ?? empty]]} />}</Section>
          <Section title="Gönderici">
            {data.warehouse ? <Facts items={[['Depo', data.warehouse.name], ...(data.sender ? partyFacts(data.sender) : [])]} /> : data.sender ? <Facts items={partyFacts(data.sender)} /> : <Empty message="Gönderici bilgisi yok." />}
          </Section>
          <Section title={`Paketler (${data.packageCount ?? data.packages.length})`}>
            {data.packages.length === 0 ? (
              <Empty message="Paket bilgisi yok." />
            ) : (
              <div className="table-scroll">
                <table className="table">
                  <thead>
                    <tr>
                      <th>İçerik</th>
                      <th>Barkod</th>
                      <th className="number">Desi</th>
                      <th className="number">Ölçülen</th>
                    </tr>
                  </thead>
                  <tbody>
                    {data.packages.map((item, index) => (
                      <tr key={index}>
                        <td className="cell-text">{item.content ?? empty}</td>
                        <td className="mono">{item.barcode ?? empty}</td>
                        <td className="number">{formatDecimal(item.desi)}</td>
                        <td className="number">{formatDecimal(item.realDesi)}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </Section>
          <Section title="Tarihler">
            <Facts items={timeFacts(data)} />
          </Section>
        </div>
      )}
      {action && <ActionDialog action={action} id={id} onClose={() => setAction(null)} />}
    </Page>
  );
}
