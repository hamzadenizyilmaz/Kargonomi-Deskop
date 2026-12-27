import { zodResolver } from '@hookform/resolvers/zod';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { useForm, type FieldPath } from 'react-hook-form';
import type { z } from 'zod';
import type { Webhook } from '../lib/contracts';
import { useAction } from '../lib/action';
import { call, toAppError } from '../lib/bridge';
import { keys, useAppData } from '../lib/queries';
import { webhookSchema } from '../lib/schemas';
import { Button, CheckField, IconButton, SelectField, TextField } from '../ui/controls';
import { Confirm, Dialog, Empty, ErrorView, Loading } from '../ui/feedback';
import { Page } from '../ui/Page';
import { useErrorToast, useToast } from '../ui/toast';

type WebhookValues = z.infer<typeof webhookSchema>;

function WebhookDialog({ webhook, onClose }: { webhook: Webhook | null; onClose: () => void }) {
  const { webhookEvents } = useAppData();
  const client = useQueryClient();
  const show = useToast();
  const { register, handleSubmit, setError, formState } = useForm<WebhookValues>({
    resolver: zodResolver(webhookSchema),
    defaultValues: webhook ?? { name: '', url: '', eventType: webhookEvents[0] ?? '', isActive: true },
  });
  const save = useAction({
    mutationFn: ({ name, url, eventType, isActive }: WebhookValues) => {
      const values = { name, url, eventType, isActive };
      return webhook ? call('webhooks.update', { id: webhook.id, webhook: values }) : call('webhooks.create', values);
    },
    onSuccess: async () => {
      show(webhook ? 'Webhook güncellendi.' : 'Webhook oluşturuldu.');
      onClose();
      await client.invalidateQueries({ queryKey: keys.webhooks });
    },
    onError: (error) => {
      for (const [field, messages] of Object.entries(toAppError(error).detail?.fieldErrors ?? {})) setError(field as FieldPath<WebhookValues>, { type: 'server', message: messages.join(' ') });
    },
  });
  const { errors } = formState;
  return (
    <Dialog title={webhook ? 'Webhook Düzenle' : 'Yeni Webhook'} onClose={onClose} locked={save.isPending}>
      <form noValidate onSubmit={(event) => void handleSubmit((values) => save.mutate(values))(event)}>
        <div className="dialog-body">
          <TextField label="Ad" required error={errors.name?.message} {...register('name')} />
          <TextField label="URL" required inputMode="url" placeholder="https://" error={errors.url?.message} {...register('url')} />
          <SelectField label="Olay" error={errors.eventType?.message} {...register('eventType')}>
            {webhookEvents.map((event) => (
              <option key={event}>{event}</option>
            ))}
          </SelectField>
          <CheckField label="Etkin" {...register('isActive')} />
          {save.error && <ErrorView error={save.error} compact />}
        </div>
        <footer>
          <Button onClick={onClose} disabled={save.isPending}>
            Vazgeç
          </Button>
          <Button type="submit" kind="primary" icon="save" busy={save.isPending}>
            {webhook ? 'Güncelle' : 'Kaydet'}
          </Button>
        </footer>
      </form>
    </Dialog>
  );
}

export function WebhooksPage() {
  const client = useQueryClient();
  const show = useToast();
  const showError = useErrorToast();
  const [editing, setEditing] = useState<Webhook | 'new' | null>(null);
  const [deleting, setDeleting] = useState<Webhook | null>(null);
  const { data, error, isFetching, refetch } = useQuery({ queryKey: keys.webhooks, queryFn: ({ signal }) => call('webhooks.list', undefined, signal) });
  const open = useAction({ mutationFn: (id: number) => call('webhooks.get', { id }), onSuccess: setEditing, onError: showError });
  const remove = useAction({
    mutationFn: (id: number) => call('webhooks.delete', { id }),
    onSuccess: async () => {
      show('Webhook silindi.');
      setDeleting(null);
      await client.invalidateQueries({ queryKey: keys.webhooks });
    },
  });
  return (
    <Page
      title="Webhook"
      actions={
        <>
          <IconButton icon="refresh" label="Yenile" busy={isFetching} onClick={() => void refetch()} />
          <Button kind="primary" icon="add" onClick={() => setEditing('new')}>
            Yeni Webhook
          </Button>
        </>
      }
    >
      {error && <ErrorView error={error} onRetry={() => void refetch()} />}
      {!data && !error && <Loading />}
      {data?.length === 0 && <Empty message="Webhook bulunamadı." />}
      {data && data.length > 0 && (
        <div className="table-scroll">
          <table className="table">
            <thead>
              <tr>
                <th>Ad</th>
                <th>URL</th>
                <th>Olay</th>
                <th>Durum</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {data.map((item) => (
                <tr key={item.id}>
                  <td className="cell-text">{item.name}</td>
                  <td className="cell-text mono" title={item.url}>{item.url}</td>
                  <td>{item.eventType}</td>
                  <td>{item.isActive ? 'Etkin' : 'Kapalı'}</td>
                  <td className="cell-actions">
                    <IconButton icon="edit" label={`${item.name} düzenle`} busy={open.isPending && open.variables === item.id} onClick={() => open.mutate(item.id)} />
                    <IconButton icon="delete" label={`${item.name} sil`} onClick={() => setDeleting(item)} />
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      {editing && <WebhookDialog webhook={editing === 'new' ? null : editing} onClose={() => setEditing(null)} />}
      {deleting && (
        <Confirm
          title="Webhook Sil"
          message={`${deleting.name} kalıcı olarak silinecek.`}
          confirmLabel="Sil"
          danger
          busy={remove.isPending}
          error={remove.error}
          onConfirm={() => remove.mutate(deleting.id)}
          onClose={() => {
            remove.reset();
            setDeleting(null);
          }}
        />
      )}
    </Page>
  );
}
