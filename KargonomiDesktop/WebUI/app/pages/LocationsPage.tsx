import { useQueryClient, type UseQueryResult } from '@tanstack/react-query';
import { useState } from 'react';
import type { LocationListView } from '../lib/contracts';
import { useAction } from '../lib/action';
import { call } from '../lib/bridge';
import { fold, formatDateTime } from '../lib/format';
import { keys, useCities, useStates } from '../lib/queries';
import { Button } from '../ui/controls';
import { Empty, ErrorView, Loading } from '../ui/feedback';
import { Page, Section } from '../ui/Page';
import { useErrorToast } from '../ui/toast';

function LocationList({ query, needle, selected, onSelect }: { query: UseQueryResult<LocationListView>; needle: string; selected?: number | null; onSelect?: (id: number) => void }) {
  const { data, error, refetch } = query;
  if (error) return <ErrorView error={error} onRetry={() => void refetch()} />;
  if (!data) return <Loading />;
  const items = data.items.filter((item) => fold(item.name).includes(fold(needle)));
  return (
    <>
      <p className="muted">
        {items.length} kayıt - {data.fromCache ? 'Önbellek' : 'Canlı'}, {formatDateTime(data.asOf)}
      </p>
      {items.length === 0 ? (
        <Empty message="Sonuç bulunamadı." />
      ) : (
        <ul className="location-list">
          {items.map((item) => (
            <li key={item.id}>
              {onSelect ? (
                <button type="button" aria-pressed={selected === item.id} onClick={() => onSelect(item.id)}>
                  <span>{item.name}</span>
                  <span className="muted">{item.id}</span>
                </button>
              ) : (
                <div>
                  <span>{item.name}</span>
                  <span className="muted">{item.id}</span>
                </div>
              )}
            </li>
          ))}
        </ul>
      )}
    </>
  );
}

export function LocationsPage() {
  const client = useQueryClient();
  const showError = useErrorToast();
  const [stateId, setStateId] = useState<number | null>(null);
  const [stateSearch, setStateSearch] = useState('');
  const [citySearch, setCitySearch] = useState('');
  const states = useStates();
  const cities = useCities(stateId);
  const refresh = useAction({
    mutationFn: async () => {
      await call('locations.clearCache');
      await client.invalidateQueries({ queryKey: keys.locations });
    },
    onError: showError,
  });
  const state = states.data?.items.find((item) => item.id === stateId);
  return (
    <Page
      title="Lokasyonlar"
      actions={
        <Button icon="refresh" busy={refresh.isPending} onClick={() => refresh.mutate()}>
          Yenile
        </Button>
      }
    >
      <div className="columns columns-fill">
        <Section title="İller">
          <input type="search" className="input" placeholder="İl ara" aria-label="İl ara" value={stateSearch} onChange={(event) => setStateSearch(event.target.value)} />
          <LocationList
            query={states}
            needle={stateSearch}
            selected={stateId}
            onSelect={(id) => {
              setStateId(id);
              setCitySearch('');
            }}
          />
        </Section>
        <Section title={state ? `${state.name} ilçeleri` : 'İlçeler'}>
          {stateId === null ? (
            <Empty message="İl seçin." />
          ) : (
            <>
              <input type="search" className="input" placeholder="İlçe ara" aria-label="İlçe ara" value={citySearch} onChange={(event) => setCitySearch(event.target.value)} />
              <LocationList query={cities} needle={citySearch} />
            </>
          )}
        </Section>
      </div>
    </Page>
  );
}
