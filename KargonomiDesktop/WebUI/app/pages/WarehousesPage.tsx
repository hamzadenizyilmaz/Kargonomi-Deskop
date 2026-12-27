import { zodResolver } from '@hookform/resolvers/zod';
import { useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { useForm, useWatch, type FieldPath, type Resolver } from 'react-hook-form';
import { useNavigate } from 'react-router';
import { useAction } from '../lib/action';
import { call, toAppError } from '../lib/bridge';
import { empty, formatPhone } from '../lib/format';
import { keys, useAppData, useSaveSettings, useWarehouses } from '../lib/queries';
import { normalizePhone, warehouseSchema } from '../lib/schemas';
import { LocationFields } from '../shipments/LocationFields';
import { Button, CheckField, IconButton, TextAreaField, TextField } from '../ui/controls';
import { Dialog, Empty, ErrorView, Loading, Notice } from '../ui/feedback';
import { Page } from '../ui/Page';
import { useErrorToast, useToast } from '../ui/toast';

interface WarehouseValues {
  name: string;
  contactName: string;
  contactPhone: string;
  address: string;
  stateId: number | null;
  cityId: number | null;
  taxNumber: string;
  isMain: boolean;
}

const resolver = zodResolver(warehouseSchema as never) as unknown as Resolver<WarehouseValues>;

function WarehouseDialog({ onClose }: { onClose: () => void }) {
  const client = useQueryClient();
  const show = useToast();
  const { register, handleSubmit, setValue, setError, control, formState } = useForm<WarehouseValues>({
    resolver,
    defaultValues: { name: '', contactName: '', contactPhone: '', address: '', stateId: null, cityId: null, taxNumber: '', isMain: false },
  });
  const [stateId, cityId] = useWatch({ control, name: ['stateId', 'cityId'] });
  const create = useAction({
    mutationFn: (values: WarehouseValues) => call('warehouses.create', { ...values, contactPhone: normalizePhone(values.contactPhone), taxNumber: values.taxNumber.trim() || null }),
    onSuccess: async () => {
      show('Depo oluşturuldu.');
      onClose();
      await client.invalidateQueries({ queryKey: keys.warehouses });
    },
    onError: (error) => {
      for (const [field, messages] of Object.entries(toAppError(error).detail?.fieldErrors ?? {})) setError(field as FieldPath<WarehouseValues>, { type: 'server', message: messages.join(' ') });
    },
  });
  const { errors } = formState;
  return (
    <Dialog title="Yeni Depo" onClose={onClose} locked={create.isPending} wide>
      <form noValidate onSubmit={(event) => void handleSubmit((values) => create.mutate(values))(event)}>
        <div className="dialog-body form-grid">
          <TextField label="Depo adı" required error={errors.name?.message} {...register('name')} />
          <TextField label="Yetkili" required error={errors.contactName?.message} {...register('contactName')} />
          <TextField label="Telefon" required inputMode="tel" error={errors.contactPhone?.message} {...register('contactPhone')} />
          <TextField label="Vergi / TC no" inputMode="numeric" error={errors.taxNumber?.message} {...register('taxNumber')} />
          <LocationFields
            stateId={stateId}
            cityId={cityId}
            stateError={errors.stateId?.message}
            cityError={errors.cityId?.message}
            onChange={(nextState, nextCity) => {
              setValue('stateId', nextState, { shouldValidate: formState.isSubmitted });
              setValue('cityId', nextCity, { shouldValidate: formState.isSubmitted });
            }}
          />
          <TextAreaField label="Adres" required wide error={errors.address?.message} {...register('address')} />
          <CheckField label="Ana depo" {...register('isMain')} />
          {create.error && (
            <div className="field-wide">
              <ErrorView error={create.error} compact />
            </div>
          )}
        </div>
        <footer>
          <Button onClick={onClose} disabled={create.isPending}>
            Vazgeç
          </Button>
          <Button type="submit" kind="primary" icon="save" busy={create.isPending}>
            Kaydet
          </Button>
        </footer>
      </form>
    </Dialog>
  );
}

export function WarehousesPage() {
  const { settings } = useAppData();
  const { data, error, isFetching, refetch } = useWarehouses();
  const save = useSaveSettings();
  const navigate = useNavigate();
  const showError = useErrorToast();
  const [creating, setCreating] = useState(false);
  return (
    <Page
      title="Depolar"
      actions={
        <>
          <IconButton icon="refresh" label="Yenile" busy={isFetching} onClick={() => void refetch()} />
          <Button kind="primary" icon="add" onClick={() => setCreating(true)}>
            Yeni Depo
          </Button>
        </>
      }
    >
      {data?.derived && <Notice kind="info">Depo listesi son gönderilerden alındı; gönderisi olmayan depolar görünmez.</Notice>}
      {error && <ErrorView error={error} onRetry={() => void refetch()} />}
      {!data && !error && <Loading />}
      {data?.items.length === 0 && <Empty message="Depo bulunamadı." />}
      {data && data.items.length > 0 && (
        <div className="table-scroll">
          <table className="table">
            <thead>
              <tr>
                <th>Depo</th>
                <th>Yetkili</th>
                <th>Telefon</th>
                <th>İl / İlçe</th>
                <th className="hide-medium">Adres</th>
                <th className="hide-small">Vergi / TC no</th>
                <th>Varsayılan</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {data.items.map((item) => (
                <tr key={item.id}>
                  <td className="cell-text">
                    {item.name}
                    {item.isMain && <span className="muted"> (Ana depo)</span>}
                  </td>
                  <td>{item.contactName ?? empty}</td>
                  <td>{formatPhone(item.contactPhone)}</td>
                  <td>{[item.state, item.city].filter(Boolean).join(' / ') || empty}</td>
                  <td className="hide-medium cell-text" title={item.address ?? undefined}>{item.address ?? empty}</td>
                  <td className="hide-small mono">{item.taxNumber ?? empty}</td>
                  <td>
                    <input
                      type="radio"
                      name="default-warehouse"
                      aria-label={`${item.name} varsayılan depo`}
                      checked={settings.defaultWarehouseId === item.id}
                      disabled={save.isPending}
                      onChange={() => save.mutate({ ...settings, defaultWarehouseId: item.id }, { onError: showError })}
                    />
                  </td>
                  <td className="cell-actions">
                    <IconButton icon="newShipment" label="Bu depodan gönderi oluştur" onClick={() => void navigate(`/new?warehouse=${item.id}`)} />
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      {creating && <WarehouseDialog onClose={() => setCreating(false)} />}
    </Page>
  );
}
