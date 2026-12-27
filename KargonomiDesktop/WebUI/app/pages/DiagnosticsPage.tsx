import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useAction } from '../lib/action';
import { call } from '../lib/bridge';
import { empty, formatBytes, formatDateTime } from '../lib/format';
import { keys } from '../lib/queries';
import { Button, IconButton } from '../ui/controls';
import { Empty, ErrorView, Loading } from '../ui/feedback';
import { Facts, Page, Section } from '../ui/Page';
import { useErrorToast, useToast } from '../ui/toast';

const credentialLabels = { stored: 'Tanımlı', missing: 'Tanımsız', unreadable: 'Okunamıyor' } as const;

export function DiagnosticsPage() {
  const client = useQueryClient();
  const show = useToast();
  const onError = useErrorToast();
  const { data, error, isFetching, refetch } = useQuery({ queryKey: keys.diagnostics, queryFn: ({ signal }) => call('diagnostics.get', undefined, signal), staleTime: 0 });
  const copy = useAction({ mutationFn: () => call('diagnostics.copy'), onSuccess: () => show('Kopyalandı.'), onError });
  const save = useAction({
    mutationFn: () => call('diagnostics.save'),
    onSuccess: (result) => {
      if (result.saved) show(`${result.fileName ?? 'Rapor'} kaydedildi.`);
    },
    onError,
  });
  const openLogs = useAction({ mutationFn: () => call('logs.open'), onError });
  const clearLogs = useAction({
    mutationFn: () => call('logs.clear'),
    onSuccess: async () => {
      show('Günlükler temizlendi.');
      await client.invalidateQueries({ queryKey: keys.diagnostics });
    },
    onError,
  });
  return (
    <Page
      title="Tanılama"
      actions={
        <>
          <IconButton icon="refresh" label="Yenile" busy={isFetching} onClick={() => void refetch()} />
          <Button icon="copy" busy={copy.isPending} onClick={() => copy.mutate()}>
            Kopyala
          </Button>
          <Button icon="report" busy={save.isPending} onClick={() => save.mutate()}>
            Raporu Kaydet
          </Button>
        </>
      }
    >
      {error && <ErrorView error={error} onRetry={() => void refetch()} />}
      {!data && !error && <Loading />}
      {data && (
        <>
          <div className="columns">
            <Section title="Uygulama">
              <Facts
                items={[
                  ['Sürüm', data.appVersion],
                  ['.NET', data.dotNetVersion],
                  ['WebView2', data.webViewVersion],
                  ['Windows', data.osVersion],
                ]}
              />
            </Section>
            <Section title="Bağlantı">
              <Facts
                items={[
                  ['API', data.apiHost],
                  ['API anahtarı', credentialLabels[data.credential]],
                  ['Ağ', data.networkAvailable ? 'Var' : 'Yok'],
                  ['Son başarılı istek', formatDateTime(data.lastSuccessAt)],
                  ['Gecikme', data.lastLatencyMs === null ? empty : `${data.lastLatencyMs} ms`],
                  ['Son hata', data.lastErrorCode ? `${data.lastErrorCode} (${formatDateTime(data.lastErrorAt)})` : empty],
                ]}
              />
            </Section>
          </div>
          <Section
            title="Günlükler"
            actions={
              <div className="row-actions">
                <span className="muted">{formatBytes(data.logSizeBytes)}</span>
                <Button icon="folder" busy={openLogs.isPending} onClick={() => openLogs.mutate()}>
                  Klasörü Aç
                </Button>
                <Button icon="clear" busy={clearLogs.isPending} onClick={() => clearLogs.mutate()}>
                  Temizle
                </Button>
              </div>
            }
          >
            {data.requests.length === 0 ? (
              <Empty message="Bu oturumda istek yok." />
            ) : (
              <div className="table-scroll">
                <table className="table">
                  <thead>
                    <tr>
                      <th>Zaman</th>
                      <th>İstek</th>
                      <th className="number">HTTP</th>
                      <th className="number">Süre</th>
                      <th className="number">Deneme</th>
                      <th>Hata</th>
                    </tr>
                  </thead>
                  <tbody>
                    {data.requests.map((item, index) => (
                      <tr key={`${item.at}-${index}`}>
                        <td>{formatDateTime(item.at)}</td>
                        <td className="mono">
                          {item.method} {item.route}
                        </td>
                        <td className="number">{item.httpStatus ?? empty}</td>
                        <td className="number">{item.durationMs} ms</td>
                        <td className="number">{item.attempts}</td>
                        <td>{item.errorCode ?? empty}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </Section>
        </>
      )}
    </Page>
  );
}
