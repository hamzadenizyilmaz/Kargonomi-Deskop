import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, type ReactNode } from 'react';
import { Controller, FormProvider, useFieldArray, useForm, useFormContext, useWatch, type FieldPath, type Resolver } from 'react-hook-form';
import { toAppError } from '../lib/bridge';
import { useWarehouses } from '../lib/queries';
import { shipmentSchema } from '../lib/schemas';
import { Button, IconButton, SelectField, TextAreaField, TextField } from '../ui/controls';
import { ErrorView } from '../ui/feedback';
import { Section } from '../ui/Page';
import { emptyPackage, type ShipmentValues } from './formModel';
import { LocationFields } from './LocationFields';

const resolver = zodResolver(shipmentSchema as never) as unknown as Resolver<ShipmentValues>;

function PartyFields({ prefix }: { prefix: 'sender' | 'buyer' }) {
  const { register, setValue, control, formState } = useFormContext<ShipmentValues>();
  const errors = formState.errors[prefix];
  const [stateId, cityId] = useWatch({ control, name: [`${prefix}.stateId`, `${prefix}.cityId`] });
  return (
    <div className="form-grid">
      <TextField label="Ad soyad" required error={errors?.name?.message} {...register(`${prefix}.name`)} />
      <TextField label="Telefon" required inputMode="tel" error={errors?.phone?.message} {...register(`${prefix}.phone`)} />
      <LocationFields
        stateId={stateId}
        cityId={cityId}
        stateError={errors?.stateId?.message}
        cityError={errors?.cityId?.message}
        onChange={(nextState, nextCity) => {
          const options = { shouldDirty: true, shouldValidate: formState.isSubmitted };
          setValue(`${prefix}.stateId`, nextState, options);
          setValue(`${prefix}.cityId`, nextCity, options);
        }}
      />
      <TextAreaField label="Adres" required wide error={errors?.address?.message} {...register(`${prefix}.address`)} />
      <TextField label="E-posta" inputMode="email" error={errors?.email?.message} {...register(`${prefix}.email`)} />
      <TextField label="Vergi / TC no" inputMode="numeric" error={errors?.taxNumber?.message} {...register(`${prefix}.taxNumber`)} />
      <TextField label="Vergi dairesi" error={errors?.taxPlace?.message} {...register(`${prefix}.taxPlace`)} />
    </div>
  );
}

function SenderSection() {
  const { register, control, setValue, formState } = useFormContext<ShipmentValues>();
  const source = useWatch({ control, name: 'source' });
  const warehouses = useWarehouses();
  const warehouseError = (formState.errors).warehouseId?.message;
  return (
    <Section
      title="Gönderici"
      actions={
        <div className="segmented" role="group" aria-label="Gönderici türü">
          <button type="button" aria-pressed={source === 'warehouse'} onClick={() => setValue('source', 'warehouse', { shouldDirty: true })}>Depo</button>
          <button type="button" aria-pressed={source === 'custom'} onClick={() => setValue('source', 'custom', { shouldDirty: true })}>Farklı gönderici</button>
        </div>
      }
    >
      {source === 'warehouse' ? (
        <div className="form-grid">
          <Controller
            control={control}
            name="warehouseId"
            render={({ field }) => (
              <SelectField label="Depo" error={warehouseError} ref={field.ref} onBlur={field.onBlur} disabled={warehouses.isPending} value={field.value ?? ''} onChange={(event) => field.onChange(event.target.value ? Number(event.target.value) : null)}>
                <option value="">{warehouses.isPending ? 'Yükleniyor...' : 'Seçin'}</option>
                {warehouses.data?.items.map((item) => (
                  <option key={item.id} value={item.id}>
                    {item.name}
                  </option>
                ))}
              </SelectField>
            )}
          />
          {warehouses.error && (
            <div className="field-wide">
              <ErrorView error={warehouses.error} compact onRetry={() => void warehouses.refetch()} />
            </div>
          )}
          <input type="hidden" {...register('source')} />
        </div>
      ) : (
        <PartyFields prefix="sender" />
      )}
    </Section>
  );
}

function PackageSection() {
  const { register, control, formState } = useFormContext<ShipmentValues>();
  const { fields, append, remove } = useFieldArray({ control, name: 'packages' });
  const errors = formState.errors.packages;
  return (
    <Section
      title={`Paketler (${fields.length})`}
      actions={
        <Button icon="add" onClick={() => append(emptyPackage)}>
          Paket Ekle
        </Button>
      }
    >
      {fields.map((field, index) => (
        <fieldset key={field.id} className="package-row">
          <legend className="visually-hidden">Paket {index + 1}</legend>
          <TextField label="Desi" required inputMode="decimal" error={errors?.[index]?.desi?.message} {...register(`packages.${index}.desi`)} />
          <TextField label="İçerik" error={errors?.[index]?.content?.message} {...register(`packages.${index}.content`)} />
          <TextField label="Barkod" error={errors?.[index]?.barcode?.message} {...register(`packages.${index}.barcode`)} />
          <IconButton icon="delete" label={`${index + 1}. paketi sil`} disabled={fields.length === 1} onClick={() => remove(index)} />
        </fieldset>
      ))}
    </Section>
  );
}

interface ShipmentFormProps {
  defaultValues: ShipmentValues;
  error: unknown;
  busy: boolean;
  submitLabel: string;
  onSubmit: (values: ShipmentValues) => void;
  onValuesChange?: (values: ShipmentValues) => void;
  onDirtyChange?: (dirty: boolean) => void;
  extraActions?: ReactNode;
}

export function ShipmentForm({ defaultValues, error, busy, submitLabel, onSubmit, onValuesChange, onDirtyChange, extraActions }: ShipmentFormProps) {
  const form = useForm<ShipmentValues>({ defaultValues, resolver });
  const { handleSubmit, setError, subscribe, formState } = form;
  const { isDirty } = formState;

  useEffect(() => {
    if (!onValuesChange) return undefined;
    return subscribe({ formState: { values: true, isDirty: true }, callback: ({ values, isDirty: dirty }) => dirty && onValuesChange(values) });
  }, [subscribe, onValuesChange]);
  useEffect(() => onDirtyChange?.(isDirty), [isDirty, onDirtyChange]);
  useEffect(() => {
    if (!error) return;
    for (const [field, messages] of Object.entries(toAppError(error).detail?.fieldErrors ?? {}))
      setError(field as FieldPath<ShipmentValues>, { type: 'server', message: messages.join(' ') });
  }, [error, setError]);

  return (
    <FormProvider {...form}>
      <form noValidate className="form" onSubmit={(event) => void handleSubmit(onSubmit)(event)}>
        <SenderSection />
        <Section title="Alıcı">
          <PartyFields prefix="buyer" />
        </Section>
        <PackageSection />
        {error !== null && error !== undefined && <ErrorView error={error} />}
        <div className="form-actions">
          {extraActions}
          <Button type="submit" kind="primary" icon="next" busy={busy}>
            {submitLabel}
          </Button>
        </div>
      </form>
    </FormProvider>
  );
}
