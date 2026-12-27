import { useQuery, useQueryClient } from '@tanstack/react-query';
import { Link, useNavigate } from 'react-router';
import type { DashboardView, StatusGroup } from '../lib/contracts';
import { useAction } from '../lib/action';
import { call } from '../lib/bridge';
import { formatCount, formatDateTime, formatMoney } from '../lib/format';
import { keys } from '../lib/queries';
import { ShipmentTable } from '../shipments/ShipmentTable';
import { Button, IconButton } from '../ui/controls';
import { ErrorView, Loading } from '../ui/feedback';
import { Page, Section } from '../ui/Page';
import { useErrorToast } from '../ui/toast';

const groups: readonly (readonly [StatusGroup, string])[] = [
  ['draft', 'Taslak'],
  ['active', 'Aktif'],
  ['delivered', 'Teslim edilen'],
  ['problem', 'Sorunlu'],
  ['cancelled', 'İptal'],
];

function Distribution({ view }: { view: DashboardView }) {
  const highest = Math.max(1, ...view.distribution.map((item) => item.count));
  return (
    <ul className="bars">
      {view.distribution.map((item) => (
        <li key={item.status}>
          <span>{item.label}</span>
          <span className="bar">
            <span className={`bar-fill bar-${item.group}`} style={{ width: `${(item.count / highest) * 100}%` }} />
          </span>
          <span className="number">{formatCount(item.count)}</span>
        </li>
      ))}
    </ul>
  );
}

export function DashboardPage() {
  const client = useQueryClient();
  const navigate = useNavigate();
  const showError = useErrorToast();
  const { data, error, isFetching, refetch } = useQuery({ queryKey: keys.dashboard, queryFn: ({ signal }) => call('dashboard.get', undefined, signal) });
  const credit = useQuery({ queryKey: keys.credit, queryFn: ({ signal }) => call('account.credit', undefined, signal) });
  const scan = useAction({ mutationFn: () => call('shipments.scan'), onSuccess: () => client.invalidateQueries({ queryKey: keys.shipments }), onError: showError });
  const refresh = () => {
    void refetch();
    void credit.refetch();
  };
  const count = (group: StatusGroup) => data?.distribution.filter((item) => item.group === group).reduce((sum, item) => sum + item.count, 0) ?? 0;

  return (
    <Page
      title="Dashboard"
      actions={
        <>
          {data && <span className="muted">Güncelleme: {formatDateTime(data.asOf)}</span>}
          <IconButton icon="refresh" label="Yenile" busy={isFetching} onClick={refresh} />
          <Button kind="primary" icon="add" onClick={() => void navigate('/new')}>
            Yeni Gönderi
          </Button>
        </>
      }
    >
      {error && <ErrorView error={error} onRetry={refresh} />}
      {!data && !error && <Loading />}
      {data && (
        <>
          <dl className="metrics">
            <div>
              <dt>Toplam gönderi</dt>
              <dd>{formatCount(data.total)}</dd>
            </div>
            {groups.map(([group, label]) => (
              <div key={group} title={data.complete ? undefined : 'Tümünü Tara ile hesaplanır.'}>
                <dt>{label}</dt>
                <dd>{data.complete ? formatCount(count(group)) : '-'}</dd>
              </div>
            ))}
            <div>
              <dt>Bakiye</dt>
              <dd>{credit.data ? formatMoney(credit.data.amount) : credit.error ? 'Alınamadı' : '-'}</dd>
            </div>
          </dl>
          <div className="columns columns-dashboard">
            <Section
              title="Durum dağılımı"
              actions={
                <Button icon="search" busy={scan.isPending} onClick={() => scan.mutate()}>
                  Tümünü Tara
                </Button>
              }
            >
              <p className="muted">
                {data.complete ? 'Tüm kayıtlar' : `Son ${formatCount(data.counted)} kayıt`}
                {data.distributionAsOf && ` - ${formatDateTime(data.distributionAsOf)}`}
              </p>
              <Distribution view={data} />
            </Section>
            <Section title="Son gönderiler" actions={<Link to="/shipments">Tümü</Link>}>
              <ShipmentTable items={data.recent} compact />
            </Section>
          </div>
        </>
      )}
    </Page>
  );
}
