import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { useNavigate, useParams } from 'react-router';
import type { PriceOffer, VatBasis } from '../lib/contracts';
import { useAction } from '../lib/action';
import { call, toAppError } from '../lib/bridge';
import { empty, formatDateTime, formatDecimal, formatMoney } from '../lib/format';
import { keys } from '../lib/queries';
import { ShipmentPicker } from '../shipments/ShipmentPicker';
import { Button, Icon, IconButton } from '../ui/controls';
import { Confirm, Empty, ErrorView, Loading, Notice } from '../ui/feedback';
import { Page } from '../ui/Page';
import { useToast } from '../ui/toast';

const vatLabels: Record<VatBasis, string> = { excluded: 'Hariç', included: 'Dahil', unspecified: 'Belirtilmemiş' };

function priceText(offer: PriceOffer): string {
  switch (offer.state) {
    case 'priced':
      return formatMoney(offer.amount);
    case 'outOfService':
      return 'Hizmet dışı bölge';
    case 'automatic':
      return 'Onayda belirlenir';
    case 'unavailable':
      return 'Fiyat yok';
  }
}

function confirmText(offer: PriceOffer): string {
  if (offer.state === 'automatic') return 'Kargo firmasını Kargonomi seçecek. Tutar onaydan önce bilinmez ve ücret oluşabilir.';
  const vat = offer.vat === 'excluded' ? ' + KDV' : offer.vat === 'included' ? ' (KDV dahil)' : ' (KDV bilgisi yok)';
  return `${offer.name}: ${formatMoney(offer.amount)}${vat}. Onay ücret oluşturabilir.`;
}

function Offers({ id }: { id: number }) {
  const client = useQueryClient();
  const navigate = useNavigate();
  const show = useToast();
  const [offer, setOffer] = useState<PriceOffer | null>(null);
  const { data, error, isFetching, refetch } = useQuery({ queryKey: keys.prices(id), queryFn: ({ signal }) => call('pricing.compare', { id }, signal), staleTime: 0, gcTime: 0 });
  const confirm = useAction({
    mutationFn: (chosen: PriceOffer) => call('pricing.confirm', { shipmentId: id, carrierId: chosen.carrierId, expectedRawPrice: chosen.rawPrice }),
    onSuccess: async () => {
      show('Kargo firması seçildi.');
      await navigate(`/shipments/${id}`);
      await client.invalidateQueries({ queryKey: keys.shipments });
      await client.invalidateQueries({ queryKey: keys.credit });
    },
    onError: (failure) => {
      if (toAppError(failure).code === 'KGD-PRC-004') void refetch();
    },
  });
  if (error) return <ErrorView error={error} onRetry={() => void refetch()} />;
  if (!data) return <Loading />;
  const close = () => {
    setOffer(null);
    confirm.reset();
  };
  return (
    <>
      <div className="summary-line">
        <span>
          {data.shipment.buyerName ?? data.shipment.buyer?.name ?? empty} - {data.shipment.packageCount ?? data.shipment.packages.length} paket, {formatDecimal(data.shipment.totalDesi)} desi
        </span>
        <span className="muted">Güncelleme: {formatDateTime(data.asOf)}</span>
        <IconButton icon="refresh" label="Yenile" busy={isFetching} onClick={() => void refetch()} />
      </div>
      {data.mixedVat && <Notice kind="info">KDV esası farklı teklifler birbiriyle karşılaştırılmaz.</Notice>}
      {data.offers.length === 0 ? (
        <Empty message="Geçerli fiyat bulunamadı." />
      ) : (
        <div className="table-scroll">
          <table className="table">
            <thead>
              <tr>
                <th>Kargo firması</th>
                <th className="number">Fiyat</th>
                <th>KDV</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {data.offers.map((item) => (
                <tr key={item.carrierId}>
                  <td>
                    {item.name}
                    {item.isCheapest && (
                      <span className="status status-delivered status-note">
                        <Icon name="success" />
                        En düşük
                      </span>
                    )}
                  </td>
                  <td className="number">{priceText(item)}</td>
                  <td>{item.state === 'priced' ? vatLabels[item.vat] : empty}</td>
                  <td className="cell-actions">
                    <Button icon="select" disabled={item.state === 'outOfService' || item.state === 'unavailable'} onClick={() => setOffer(item)}>
                      Seç
                    </Button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      {offer && (
        <Confirm title="Kargo Firmasını Onayla" message={confirmText(offer)} confirmLabel="Onayla" busy={confirm.isPending} error={confirm.error} onConfirm={() => confirm.mutate(offer)} onClose={close} />
      )}
    </>
  );
}

export function PricingPage() {
  const { id: param } = useParams();
  const navigate = useNavigate();
  const id = param === undefined ? null : Number(param);
  return (
    <Page title="Fiyat Karşılaştırma" actions={<ShipmentPicker key={id} value={id} onPick={(next) => void navigate(`/pricing/${next}`)} />}>
      {id === null ? <Empty message="Fiyatları görmek için gönderi numarası girin." /> : <Offers key={id} id={id} />}
    </Page>
  );
}
