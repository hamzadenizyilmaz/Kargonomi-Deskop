import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { Controller, useForm } from 'react-hook-form';
import type { AppSettings, UpdateView } from '../lib/contracts';
import { useAction } from '../lib/action';
import { call, subscribe } from '../lib/bridge';
import { useAppData, useConnection, useCredentials, usePrinters, useSaveSettings, useUpdateCheck, useWarehouses } from '../lib/queries';
import { settingsSchema } from '../lib/schemas';
import { BarcodeOptionFields } from '../shipments/BarcodeOptionFields';
import { Button, CheckField, Icon, SelectField, TextField } from '../ui/controls';
import { Confirm, ErrorView, Notice } from '../ui/feedback';
import { Facts, Page, Section } from '../ui/Page';
import { useErrorToast, useToast } from '../ui/toast';

function ConnectionSection() {
  const { credential } = useAppData();
  const { data, error, isFetching, refetch } = useConnection();
  const { prompt, remove } = useCredentials();
  const show = useToast();
  const [removing, setRemoving] = useState(false);
  const stored = credential === 'stored';
  return (
    <Section title="API bağlantısı">
      <p className="inline">
        <Icon name="security" />
        {stored ? 'API anahtarı Windows hesabınıza bağlı şifreli olarak saklanıyor.' : 'API anahtarı tanımlı değil.'}
      </p>
      {stored && data && !isFetching && (
        <p role="status" className="inline">
          <Icon name={data.connected ? 'success' : 'error'} />
          {data.connected ? `Bağlantı başarılı. ${data.latencyMs ?? 0} ms` : `Bağlantı kurulamadı. ${data.message ?? ''} (${data.errorCode ?? ''})`}
        </p>
      )}
      {(error ?? prompt.error) && <ErrorView error={error ?? prompt.error} compact />}
      <div className="row-actions">
        <Button icon="connection" busy={isFetching} disabled={!stored} onClick={() => void refetch()}>
          Bağlantıyı Test Et
        </Button>
        <Button icon="key" busy={prompt.isPending} onClick={() => prompt.mutate()}>
          {stored ? 'Anahtarı Değiştir' : 'Anahtar Tanımla'}
        </Button>
        {credential !== 'missing' && (
          <Button kind="danger" icon="delete" onClick={() => setRemoving(true)}>
            Anahtarı Kaldır
          </Button>
        )}
      </div>
      {removing && (
        <Confirm
          title="API Anahtarını Kaldır"
          message="Anahtar bu bilgisayardan silinecek."
          confirmLabel="Kaldır"
          danger
          busy={remove.isPending}
          error={remove.error}
          onConfirm={() =>
            remove.mutate(undefined, {
              onSuccess: () => {
                setRemoving(false);
                show('API anahtarı kaldırıldı.');
              },
            })
          }
          onClose={() => setRemoving(false)}
        />
      )}
    </Section>
  );
}

function UpdateSection() {
  const { version } = useAppData();
  const onError = useErrorToast();
  const [progress, setProgress] = useState<number | null>(null);
  const [downloaded, setDownloaded] = useState<UpdateView | null>(null);
  const check = useUpdateCheck();
  useEffect(() => subscribe('updates.progress', setProgress), []);
  const download = useAction({ mutationFn: () => call('updates.download'), onSuccess: setDownloaded, onError, onSettled: () => setProgress(null) });
  const install = useAction({ mutationFn: () => call('updates.install'), onError });
  const openRelease = useAction({ mutationFn: (url: string) => call('app.openUrl', { url }), onError });
  const update = downloaded ?? check.data;
  return (
    <Section title="Güncelleme">
      <Facts items={[['Sürüm', version], ['Lisans', 'GPL-3.0, bağımsız istemci'], ...(update?.nextVersion ? [['Yeni sürüm', update.nextVersion] as const] : [])]} />
      {update?.phase === 'upToDate' && <p role="status">Uygulama güncel.</p>}
      {update && update.phase !== 'upToDate' && !update.canInstall && <p>Yeni sürümü yayın sayfasından indirebilirsiniz.</p>}
      {update?.notes && (
        <details>
          <summary>Sürüm notları</summary>
          <p className="notes">{update.notes}</p>
        </details>
      )}
      {check.error && <ErrorView error={check.error} compact />}
      {download.isPending && <progress max={100} value={progress ?? 0} aria-label="İndirme" />}
      <div className="row-actions">
        <Button icon="refresh" busy={check.isFetching} disabled={download.isPending} onClick={() => void check.refetch()}>
          Güncelleme Kontrolü
        </Button>
        {update?.releaseUrl && <Button icon="external" onClick={() => openRelease.mutate(update.releaseUrl ?? '')}>Yayın Sayfası</Button>}
        {update?.phase === 'available' && update.canInstall && (
          <Button kind="primary" icon="download" busy={download.isPending} onClick={() => download.mutate()}>
            İndir
          </Button>
        )}
        {update?.phase === 'ready' && (
          <Button kind="primary" icon="install" busy={install.isPending} onClick={() => install.mutate()}>
            Kur ve Yeniden Başlat
          </Button>
        )}
      </div>
    </Section>
  );
}

function Preferences() {
  const { settings, credential } = useAppData();
  const show = useToast();
  const save = useSaveSettings();
  const printers = usePrinters();
  const { register, control, handleSubmit, reset, formState } = useForm<AppSettings>({ values: settings, resolver: zodResolver(settingsSchema) });
  const { errors } = formState;
  return (
    <form noValidate className="form-stack" onSubmit={(event) => void handleSubmit((values) => save.mutate(values, { onSuccess: () => show('Ayarlar kaydedildi.') }))(event)}>
      <div className="columns">
        <Section title="Uygulama">
          <div className="form-grid">
          <SelectField label="Tema" {...register('theme')}>
            <option value="system">Sistem</option>
            <option value="light">Açık</option>
            <option value="dark">Koyu</option>
          </SelectField>
          <TextField label="API zaman aşımı (saniye)" type="number" required error={errors.timeoutSeconds?.message} {...register('timeoutSeconds', { valueAsNumber: true })} />
          <TextField label="Günlük saklama (gün)" type="number" required error={errors.logRetentionDays?.message} {...register('logRetentionDays', { valueAsNumber: true })} />
          {credential === 'stored' && <Controller control={control} name="defaultWarehouseId" render={({ field }) => <DefaultWarehouse value={field.value} onChange={field.onChange} />} />}
          </div>
          <CheckField label="Güncellemeleri otomatik denetle" {...register('checkUpdatesOnStart')} />
        </Section>
        <Section title="Yazdırma">
          <div className="form-grid">
          <Controller
            control={control}
            name="defaultPrinter"
            render={({ field }) => (
              <SelectField label="Varsayılan yazıcı" value={field.value ?? ''} onChange={(event) => field.onChange(event.target.value || null)}>
                <option value="">Windows varsayılanı</option>
                {[...new Set([...(field.value ? [field.value] : []), ...(printers.data?.map((item) => item.name) ?? [])])].map((name) => (
                  <option key={name}>{name}</option>
                ))}
              </SelectField>
            )}
          />
          <TextField label="Kopya" type="number" required error={errors.printCopies?.message} {...register('printCopies', { valueAsNumber: true })} />
          <Controller control={control} name="barcode" render={({ field }) => <BarcodeOptionFields value={field.value} onChange={field.onChange} />} />
          </div>
        </Section>
      </div>
      {save.error && <ErrorView error={save.error} compact />}
      <div className="form-actions">
        <Button disabled={!formState.isDirty || save.isPending} onClick={() => reset()}>
          Vazgeç
        </Button>
        <Button type="submit" kind="primary" icon="save" disabled={!formState.isDirty} busy={save.isPending}>
          Kaydet
        </Button>
      </div>
    </form>
  );
}

function DefaultWarehouse({ value, onChange }: { value: number | null; onChange: (value: number | null) => void }) {
  const { data } = useWarehouses();
  return (
    <SelectField label="Varsayılan depo" value={value ?? ''} onChange={(event) => onChange(event.target.value ? Number(event.target.value) : null)}>
      <option value="">Yok</option>
      {value !== null && !data?.items.some((item) => item.id === value) && <option value={value}>{value}</option>}
      {data?.items.map((item) => (
        <option key={item.id} value={item.id}>
          {item.name}
        </option>
      ))}
    </SelectField>
  );
}

export function SettingsPage() {
  const { settingsRecovered } = useAppData();
  return (
    <Page title="Ayarlar">
      {settingsRecovered && <Notice kind="warning">Ayar dosyası okunamadı, varsayılanlar yüklendi.</Notice>}
      <div className="columns">
        <ConnectionSection />
        <UpdateSection />
      </div>
      <Preferences />
    </Page>
  );
}
