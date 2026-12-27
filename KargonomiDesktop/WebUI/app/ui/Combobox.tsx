import { useId, useState, type KeyboardEvent, type Ref } from 'react';
import { fold } from '../lib/format';
import { Field, Icon } from './controls';

export interface Option {
  id: number;
  name: string;
}

interface ComboboxProps {
  label: string;
  options: readonly Option[];
  value: number | null;
  onChange: (value: number | null) => void;
  onBlur?: () => void;
  error?: string | undefined;
  disabled?: boolean;
  loading?: boolean;
  ref?: Ref<HTMLInputElement>;
}

export function Combobox({ label, options, value, onChange, onBlur, error, disabled = false, loading = false, ref }: ComboboxProps) {
  const listId = useId();
  const [text, setText] = useState<string | null>(null);
  const [active, setActive] = useState(0);
  const selected = options.find((option) => option.id === value);
  const open = text !== null;
  const needle = fold(text ?? '');
  const matches = open ? options.filter((option) => fold(option.name).includes(needle)) : [];

  const show = (next: string) => {
    setText(next);
    setActive(0);
  };
  const choose = (option: Option | undefined) => {
    if (!option) return;
    setText(null);
    if (option.id !== value) onChange(option.id);
  };
  const onKeyDown = (event: KeyboardEvent) => {
    if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
      event.preventDefault();
      if (!open) show('');
      else setActive((index) => Math.max(0, Math.min(matches.length - 1, index + (event.key === 'ArrowDown' ? 1 : -1))));
    } else if (event.key === 'Enter' && open) {
      event.preventDefault();
      choose(matches[active]);
    } else if (event.key === 'Escape' && open) {
      event.stopPropagation();
      event.preventDefault();
      setText(null);
    }
  };

  return (
    <Field label={label} error={error} required>
      {(control) => (
        <div className="combobox">
          <input
            {...control}
            ref={ref}
            className="input"
            role="combobox"
            autoComplete="off"
            aria-expanded={open}
            aria-controls={listId}
            aria-autocomplete="list"
            aria-activedescendant={open && matches[active] ? `${listId}-${matches[active].id}` : undefined}
            disabled={disabled || loading}
            placeholder={loading ? 'Yükleniyor...' : 'Seçin'}
            value={text ?? selected?.name ?? ''}
            onChange={(event) => {
              show(event.target.value);
              if (event.target.value === '' && value !== null) onChange(null);
            }}
            onClick={() => {
              if (!open) show('');
            }}
            onKeyDown={onKeyDown}
            onBlur={() => {
              setText(null);
              onBlur?.();
            }}
          />
          <Icon name="descending" />
          {open && (
            <ul id={listId} role="listbox" aria-label={label} className="combobox-list">
              {matches.map((option, index) => (
                <li
                  key={option.id}
                  id={`${listId}-${option.id}`}
                  role="option"
                  aria-selected={option.id === value}
                  className={index === active ? 'active' : undefined}
                  ref={index === active ? (element) => element?.scrollIntoView({ block: 'nearest' }) : undefined}
                  onMouseDown={(event) => {
                    event.preventDefault();
                    choose(option);
                  }}
                >
                  {option.name}
                </li>
              ))}
              {matches.length === 0 && <li className="combobox-empty">Sonuç bulunamadı.</li>}
            </ul>
          )}
        </div>
      )}
    </Field>
  );
}
