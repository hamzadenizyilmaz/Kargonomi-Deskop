import { QueryClient, keepPreviousData, useQuery, useQueryClient, type QueryKey } from '@tanstack/react-query';
import { useEffect } from 'react';
import type { AppSettings, BootstrapView, ShipmentQuery } from './contracts';
import { useAction } from './action';
import { call, subscribe } from './bridge';

export function createQueryClient(): QueryClient {
  return new QueryClient({
    defaultOptions: {
      queries: { retry: false, staleTime: 30_000, gcTime: 5 * 60_000, refetchOnWindowFocus: false, refetchOnReconnect: false, networkMode: 'always' },
      mutations: { retry: false, networkMode: 'always' },
    },
  });
}

export const keys = {
  bootstrap: ['bootstrap'],
  connection: ['connection'],
  shipments: ['shipments'],
  shipment: (id: number) => ['shipments', 'detail', id],
  shipmentList: (query: ShipmentQuery) => ['shipments', 'list', query],
  dashboard: ['shipments', 'dashboard'],
  prices: (id: number) => ['shipments', 'prices', id],
  pending: ['pending'],
  warehouses: ['warehouses'],
  locations: ['locations'],
  states: ['locations', 'states'],
  cities: (stateId: number) => ['locations', 'cities', stateId],
  webhooks: ['webhooks'],
  credit: ['credit'],
  printers: ['printers'],
  diagnostics: ['diagnostics'],
  updates: ['updates'],
  draft: ['draft'],
} as const satisfies Record<string, QueryKey | ((...args: never[]) => QueryKey)>;

const long = 60 * 60_000;

export const useBootstrap = () => useQuery({ queryKey: keys.bootstrap, queryFn: ({ signal }) => call('app.bootstrap', undefined, signal), staleTime: Infinity, gcTime: Infinity });

export function useAppData(): BootstrapView {
  const { data } = useBootstrap();
  if (!data) throw new Error('Açılış verisi yüklenmeden kullanıldı.');
  return data;
}

export function useConnection() {
  const enabled = useAppData().credential === 'stored';
  return useQuery({ queryKey: keys.connection, queryFn: ({ signal }) => call('connection.test', undefined, signal), staleTime: long, enabled });
}

export const useShipments = (query: ShipmentQuery) =>
  useQuery({ queryKey: keys.shipmentList(query), queryFn: ({ signal }) => call('shipments.query', query, signal), placeholderData: keepPreviousData });

export const useShipment = (id: number) => useQuery({ queryKey: keys.shipment(id), queryFn: ({ signal }) => call('shipments.get', { id }, signal) });

export const useWarehouses = () => useQuery({ queryKey: keys.warehouses, queryFn: ({ signal }) => call('warehouses.list', undefined, signal), staleTime: 5 * 60_000 });

export const useStates = () => useQuery({ queryKey: keys.states, queryFn: ({ signal }) => call('locations.states', { refresh: false }, signal), staleTime: long });

export const useCities = (stateId: number | null) =>
  useQuery({ queryKey: keys.cities(stateId ?? 0), queryFn: ({ signal }) => call('locations.cities', { stateId: stateId ?? 0, refresh: false }, signal), staleTime: long, enabled: stateId !== null });

export const usePrinters = () => useQuery({ queryKey: keys.printers, queryFn: ({ signal }) => call('printers.list', undefined, signal) });

export function useUpdateCheck() {
  const enabled = useAppData().settings.checkUpdatesOnStart;
  return useQuery({ queryKey: keys.updates, queryFn: ({ signal }) => call('updates.check', undefined, signal), staleTime: Infinity, gcTime: Infinity, enabled });
}

export const usePending = () => useQuery({ queryKey: keys.pending, queryFn: ({ signal }) => call('pending.list', undefined, signal) });

export function useSaveSettings() {
  const client = useQueryClient();
  return useAction({
    mutationFn: (settings: AppSettings) => call('settings.save', settings),
    onSuccess: (settings) => {
      client.setQueryData<BootstrapView>(keys.bootstrap, (current) => current && { ...current, settings, settingsRecovered: false });
    },
  });
}

export function useCredentials() {
  const client = useQueryClient();
  const apply = (state: BootstrapView['credential']) => {
    client.setQueryData<BootstrapView>(keys.bootstrap, (current) => current && { ...current, credential: state });
    client.removeQueries({ predicate: (query) => query.queryKey[0] !== keys.bootstrap[0] });
  };
  const prompt = useAction({
    mutationFn: () => call('credentials.prompt'),
    onSuccess: (result) => {
      if (result.changed) apply(result.state);
    },
  });
  const remove = useAction({ mutationFn: () => call('credentials.remove'), onSuccess: (result) => apply(result.state) });
  return { prompt, remove };
}

export function useNetworkRecovery(): void {
  const client = useQueryClient();
  useEffect(
    () =>
      subscribe('network.changed', () => {
        void client.invalidateQueries({ queryKey: keys.connection });
        void client.invalidateQueries({ predicate: (query) => query.state.status === 'error' });
      }),
    [client],
  );
}
