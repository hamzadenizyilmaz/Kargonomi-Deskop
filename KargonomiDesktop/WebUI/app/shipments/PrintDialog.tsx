import { useRef, useState } from 'react';
import type { BarcodeOptions } from '../lib/contracts';
import { useAction } from '../lib/action';
import { call } from '../lib/bridge';
import { useAppData, usePrinters } from '../lib/queries';
import { Button, Icon, SelectField, TextField } from '../ui/controls';
import { Dialog, ErrorView, Loading } from '../ui/feedback';

interface PrintDialogProps {
  shipmentIds: readonly number[];
  options: BarcodeOptions | null;
  onClose: () => void;
}

export function PrintDialog({ shipmentIds, options, onClose }: PrintDialogProps) {
  const { settings } = useAppData();
  const printers = usePrinters();
  const [chosen, setChosen] = useState<string | null>(null);
  const [copies, setCopies] = useState(settings.printCopies);
  const abort = useRef<AbortController>(null);
  const available = printers.data ?? [];
  const printer = [chosen, settings.defaultPrinter].find((name) => available.some((item) => item.name === name)) ?? available.find((item) => item.isDefault)?.name ?? available[0]?.name ?? null;
  const validCopies = Number.isInteger(copies) && copies >= 1 && copies <= 20;
  const print = useAction({
    mutationFn: () => {
      abort.current = new AbortController();
      return call('barcode.print', { shipmentIds: [...shipmentIds], printer, copies, options }, abort.current.signal);
    },
  });
  const accepted = print.data?.items.filter((item) => item.accepted).length ?? 0;

  return (
    <Dialog title="Yazdır" onClose={onClose} locked={print.isPending}>
      <div className="dialog-body">
        {printers.isPending && <Loading />}
        {printers.error && <ErrorView error={printers.error} compact onRetry={() => void printers.refetch()} />}
        {printers.data?.length === 0 && <p role="alert">Yazıcı bulunamadı.</p>}
        {available.length > 0 && !print.data && (
          <>
            <p>{shipmentIds.length} gönderi barkodu</p>
            <SelectField label="Yazıcı" value={printer ?? ''} disabled={print.isPending} onChange={(event) => setChosen(event.target.value)}>
              {available.map((item) => (
                <option key={item.name} value={item.name}>
                  {item.name}
                </option>
              ))}
            </SelectField>
            <TextField
              label="Kopya"
              type="number"
              min={1}
              max={20}
              required
              value={Number.isNaN(copies) ? '' : copies}
              disabled={print.isPending}
              error={validCopies ? undefined : '1-20 arasında olmalı.'}
              onChange={(event) => setCopies(event.target.valueAsNumber)}
            />
          </>
        )}
        {print.error && <ErrorView error={print.error} compact />}
        {print.data && (
          <>
            <p>
              {accepted} / {print.data.items.length} belge yazdırma kuyruğuna gönderildi.
            </p>
            <ul className="result-list">
              {print.data.items
                .filter((item) => !item.accepted)
                .map((item) => (
                  <li key={item.shipmentId}>
                    <Icon name="error" /> {item.shipmentId}: {item.message} <code>{item.errorCode}</code>
                  </li>
                ))}
            </ul>
          </>
        )}
      </div>
      <footer>
        {print.isPending ? <Button onClick={() => abort.current?.abort()}>İptal</Button> : <Button onClick={onClose}>Kapat</Button>}
        {!print.data && (
          <Button kind="primary" icon="print" busy={print.isPending} disabled={printer === null || !validCopies} onClick={() => print.mutate()}>
            Yazdır
          </Button>
        )}
      </footer>
    </Dialog>
  );
}
