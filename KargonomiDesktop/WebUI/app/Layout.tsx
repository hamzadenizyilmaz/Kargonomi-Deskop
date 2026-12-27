import { useQueryClient } from '@tanstack/react-query';
import { useEffect, useState } from 'react';
import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router';
import type { PendingView } from './lib/contracts';
import { useAction } from './lib/action';
import { call } from './lib/bridge';
import { formatDateTime } from './lib/format';
import { keys, useAppData, useConnection, useNetworkRecovery, usePending, useUpdateCheck } from './lib/queries';
import logo from './logo.png';
import { Button, Icon } from './ui/controls';
import { ErrorBoundary } from './ui/ErrorBoundary';
import { Dialog, ErrorView, Notice } from './ui/feedback';
import type { IconName } from './ui/icons';
import { useToast } from './ui/toast';

const menu: readonly { to: string; label: string; icon: IconName; end?: boolean }[] = [
  { to: '/', label: 'Dashboard', icon: 'dashboard', end: true },
  { to: '/shipments', label: 'Gönderiler', icon: 'shipments' },
  { to: '/new', label: 'Yeni Gönderi', icon: 'newShipment' },
  { to: '/pricing', label: 'Fiyat Karşılaştırma', icon: 'pricing' },
  { to: '/barcode', label: 'Barkod', icon: 'barcode' },
  { to: '/warehouses', label: 'Depolar', icon: 'warehouses' },
  { to: '/locations', label: 'Lokasyonlar', icon: 'locations' },
  { to: '/webhooks', label: 'Webhook', icon: 'webhooks' },
  { to: '/credit', label: 'Bakiye', icon: 'credit' },
  { to: '/diagnostics', label: 'Tanılama', icon: 'diagnostics' },
  { to: '/settings', label: 'Ayarlar', icon: 'settings' },
];

function ConnectionStatus() {
  const { credential } = useAppData();
  const { data, isFetching, refetch } = useConnection();
  const [tone, label] =
    credential !== 'stored' ? (['warning', 'API anahtarı yok'] as const)
    : isFetching ? (['info', 'Kontrol ediliyor'] as const)
    : data?.connected ? (['success', 'Bağlı'] as const)
    : (['error', 'Bağlantı yok'] as const);
  return (
    <button type="button" className={`connection connection-${tone}`} title={`Bağlantıyı Test Et${data ? ` (son: ${formatDateTime(data.checkedAt)})` : ''}`} disabled={credential !== 'stored' || isFetching} onClick={() => void refetch()}>
      <Icon name={tone === 'success' ? 'connection' : tone} />
      <span>{label}</span>
    </button>
  );
}

function PendingRow({ entry }: { entry: PendingView }) {
  const client = useQueryClient();
  const navigate = useNavigate();
  const show = useToast();
  const refresh = () => client.invalidateQueries({ queryKey: keys.pending });
  const reconcile = useAction({
    mutationFn: () => call('pending.reconcile', { clientKey: entry.clientKey }),
    onSuccess: async (result) => {
      if (!result.found || result.shipmentId === null) return;
      show('Gönderi API kayıtlarında bulundu.');
      await client.invalidateQueries({ queryKey: keys.shipments });
      await navigate(`/shipments/${result.shipmentId}`);
      await refresh();
    },
  });
  const dismiss = useAction({ mutationFn: () => call('pending.dismiss', { clientKey: entry.clientKey }), onSuccess: refresh });
  const busy = reconcile.isPending || dismiss.isPending;
  return (
    <li>
      <div>
        <strong>{entry.buyerName}</strong>
        <span className="muted"> {formatDateTime(entry.startedAt)}</span>
        {reconcile.data?.found === false && <p>Kayıt bulunamadı.</p>}
        {(reconcile.error ?? dismiss.error) && <ErrorView error={reconcile.error ?? dismiss.error} compact />}
      </div>
      <div className="row-actions">
        <Button icon="search" busy={reconcile.isPending} disabled={busy} onClick={() => reconcile.mutate()}>
          Kontrol Et
        </Button>
        {reconcile.data?.found === false && (
          <Button icon="close" busy={dismiss.isPending} disabled={busy} onClick={() => dismiss.mutate()}>
            Oluşmadı, Kapat
          </Button>
        )}
      </div>
    </li>
  );
}

function PendingBar() {
  const { data } = usePending();
  const [open, setOpen] = useState(false);
  if (!data?.length) return null;
  return (
    <>
      <Notice kind="warning">
        Sonucu doğrulanmamış {data.length} gönderi var.{' '}
        <button type="button" className="link" onClick={() => setOpen(true)}>
          İncele
        </button>
      </Notice>
      {open && (
        <Dialog title="Doğrulanmamış Gönderiler" onClose={() => setOpen(false)} wide>
          <ul className="pending-list">
            {data.map((entry) => (
              <PendingRow key={entry.clientKey} entry={entry} />
            ))}
          </ul>
        </Dialog>
      )}
    </>
  );
}

function useShortcuts(): void {
  const navigate = useNavigate();
  const client = useQueryClient();
  useEffect(() => {
    const onKeyDown = (event: KeyboardEvent) => {
      if (document.querySelector('dialog[open]')) return;
      const key = event.key.toLowerCase();
      if (event.key === 'F5') void client.invalidateQueries({ refetchType: 'active', predicate: (query) => query.queryKey[0] !== keys.bootstrap[0] });
      else if (event.ctrlKey && key === 'n') void navigate('/new');
      else if (event.ctrlKey && key === 'f') document.querySelector<HTMLInputElement>('input[type=search]')?.focus();
      else return;
      event.preventDefault();
    };
    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, [client, navigate]);
}

export function Layout() {
  const { pathname } = useLocation();
  const { version } = useAppData();
  const update = useUpdateCheck();
  useShortcuts();
  useNetworkRecovery();
  return (
    <div className="shell">
      <nav className="sidebar" aria-label="Ana menü">
        <img src={logo} alt="Kargonomi" className="logo" width="337" height="37" />
        <ul>
          {menu.map(({ to, label, icon, end }) => (
            <li key={to}>
              <NavLink to={to} end={end ?? false} title={label}>
                <Icon name={icon} />
                <span>{label}</span>
              </NavLink>
            </li>
          ))}
        </ul>
        <ConnectionStatus />
        <p className="version">
          {version}
          {update.data?.nextVersion && <Link to="/settings">Yeni sürüm: {update.data.nextVersion}</Link>}
        </p>
      </nav>
      <main className="main">
        <PendingBar />
        <ErrorBoundary resetKey={pathname}>
          <Outlet />
        </ErrorBoundary>
      </main>
    </div>
  );
}
