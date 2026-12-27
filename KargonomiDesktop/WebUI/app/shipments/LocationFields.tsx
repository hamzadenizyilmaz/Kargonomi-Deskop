import { useCities, useStates } from '../lib/queries';
import { Combobox } from '../ui/Combobox';
import { ErrorView } from '../ui/feedback';

interface LocationFieldsProps {
  stateId: number | null;
  cityId: number | null;
  onChange: (stateId: number | null, cityId: number | null) => void;
  stateError: string | undefined;
  cityError: string | undefined;
  disabled?: boolean;
}

export function LocationFields({ stateId, cityId, onChange, stateError, cityError, disabled = false }: LocationFieldsProps) {
  const states = useStates();
  const cities = useCities(stateId);
  const failed = states.error ? states : cities.error ? cities : null;
  return (
    <>
      <Combobox label="İl" options={states.data?.items ?? []} value={stateId} loading={states.isPending} disabled={disabled} error={stateError} onChange={(next) => onChange(next, null)} />
      <Combobox label="İlçe" options={cities.data?.items ?? []} value={cityId} loading={stateId !== null && cities.isPending} disabled={disabled || stateId === null} error={cityError} onChange={(next) => onChange(stateId, next)} />
      {failed && (
        <div className="field-wide">
          <ErrorView error={failed.error} compact onRetry={() => void failed.refetch()} />
        </div>
      )}
    </>
  );
}
