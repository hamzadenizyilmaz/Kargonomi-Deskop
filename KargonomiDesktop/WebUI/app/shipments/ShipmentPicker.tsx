import { useState, type SyntheticEvent } from 'react';
import { Button } from '../ui/controls';

export function ShipmentPicker({ value, onPick }: { value: number | null; onPick: (id: number) => void }) {
  const [text, setText] = useState(value === null ? '' : String(value));
  const id = /^[1-9]\d{0,14}$/.test(text.trim()) ? Number(text) : null;
  const submit = (event: SyntheticEvent) => {
    event.preventDefault();
    if (id !== null) onPick(id);
  };
  return (
    <form className="picker" onSubmit={submit}>
      <input className="input" inputMode="numeric" autoComplete="off" aria-label="Gönderi no" placeholder="Gönderi no" value={text} onChange={(event) => setText(event.target.value)} />
      <Button type="submit" icon="search" disabled={id === null}>
        Ara
      </Button>
    </form>
  );
}
