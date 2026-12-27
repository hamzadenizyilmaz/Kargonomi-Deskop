import { useQuery } from '@tanstack/react-query';
import { call } from '../lib/bridge';
import { formatDateTime, formatMoney } from '../lib/format';
import { keys } from '../lib/queries';
import { Button } from '../ui/controls';
import { ErrorView, Loading } from '../ui/feedback';
import { Facts, Page } from '../ui/Page';

export function CreditPage() {
  const { data, error, isFetching, refetch } = useQuery({ queryKey: keys.credit, queryFn: ({ signal }) => call('account.credit', undefined, signal) });
  return (
    <Page
      title="Bakiye"
      actions={
        <Button icon="refresh" busy={isFetching} onClick={() => void refetch()}>
          Yenile
        </Button>
      }
    >
      {error && <ErrorView error={error} onRetry={() => void refetch()} />}
      {!data && !error && <Loading />}
      {data && !error && (
        <Facts
          items={[
            ['Kullanılabilir bakiye', <strong key="amount" className="amount">{formatMoney(data.amount)}</strong>],
            ['Para birimi', 'TRY'],
            ['Son güncelleme', formatDateTime(data.asOf)],
          ]}
        />
      )}
    </Page>
  );
}
