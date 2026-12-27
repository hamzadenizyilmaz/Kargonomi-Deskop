import { useAppData, useCredentials } from '../lib/queries';
import { Button } from '../ui/controls';
import { ErrorView } from '../ui/feedback';
import { Page } from '../ui/Page';

export function SetupPage() {
  const { credential } = useAppData();
  const { prompt } = useCredentials();
  return (
    <Page title="API Bağlantısı">
      <div className="setup">
        <p>{credential === 'unreadable' ? 'Kayıtlı API anahtarı okunamadı. Anahtarı yeniden girin.' : 'Devam etmek için Kargonomi API anahtarınızı tanımlayın.'}</p>
        <Button kind="primary" icon="key" busy={prompt.isPending} onClick={() => prompt.mutate()}>
          API Anahtarı Tanımla
        </Button>
        {prompt.error && <ErrorView error={prompt.error} />}
      </div>
    </Page>
  );
}
