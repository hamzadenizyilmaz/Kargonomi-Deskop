import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { useNavigate, useParams } from 'react-router';
import type { BarcodeOptions } from '../lib/contracts';
import { useAction } from '../lib/action';
import { call } from '../lib/bridge';
import { formatBytes } from '../lib/format';
import { useAppData } from '../lib/queries';
import { BarcodeOptionFields } from '../shipments/BarcodeOptionFields';
import { PrintDialog } from '../shipments/PrintDialog';
import { ShipmentPicker } from '../shipments/ShipmentPicker';
import { Button } from '../ui/controls';
import { Empty, ErrorView, Loading } from '../ui/feedback';
import { Page } from '../ui/Page';
import { useErrorToast, useToast } from '../ui/toast';

function Barcode({ id }: { id: number }) {
  const { settings } = useAppData();
  const show = useToast();
  const showError = useErrorToast();
  const [options, setOptions] = useState<BarcodeOptions>(settings.barcode);
  const [printing, setPrinting] = useState(false);
  const [brokenPreview, setBrokenPreview] = useState<string | null>(null);
  const { data, error, refetch } = useQuery({ queryKey: ['barcode', id, options], queryFn: ({ signal }) => call('barcode.load', { shipmentId: id, options }, signal), staleTime: 0, gcTime: 0 });
  const save = useAction({
    mutationFn: (documentId: string) => call('barcode.save', { documentId }),
    onSuccess: (result) => {
      if (result.saved) show(`${result.fileName ?? 'Dosya'} kaydedildi.`);
    },
    onError: showError,
  });
  return (
    <div className="barcode">
      <div className="barcode-side">
        <BarcodeOptionFields value={options} onChange={setOptions} />
        <Button kind="primary" icon="print" disabled={!data} onClick={() => setPrinting(true)}>
          Yazdır
        </Button>
        <Button icon="pdf" busy={save.isPending} disabled={!data} onClick={() => data && save.mutate(data.documentId)}>
          PDF Kaydet
        </Button>
        {data && (
          <p className="muted">
            {data.pageCount} sayfa, {formatBytes(data.sizeBytes)}
          </p>
        )}
      </div>
      <div className="barcode-preview">
        {error && <ErrorView error={error} onRetry={() => void refetch()} />}
        {!data && !error && <Loading />}
        {data && brokenPreview === data.documentId && (
          <Empty message="Önizlemenin süresi doldu.">
            <Button icon="refresh" onClick={() => void refetch()}>
              Yenile
            </Button>
          </Empty>
        )}
        {data && brokenPreview !== data.documentId && data.pageUrls.map((url, index) => <img key={url} src={url} alt={`Barkod sayfa ${index + 1}`} onError={() => setBrokenPreview(data.documentId)} />)}
      </div>
      {printing && <PrintDialog shipmentIds={[id]} options={options} onClose={() => setPrinting(false)} />}
    </div>
  );
}

export function BarcodePage() {
  const { id: param } = useParams();
  const navigate = useNavigate();
  const id = param === undefined ? null : Number(param);
  return (
    <Page title="Barkod" actions={<ShipmentPicker key={id} value={id} onPick={(next) => void navigate(`/barcode/${next}`)} />}>
      {id === null ? <Empty message="Barkodu görmek için gönderi numarası girin." /> : <Barcode key={id} id={id} />}
    </Page>
  );
}
