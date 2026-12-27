import type { BarcodeOptions } from '../lib/contracts';
import { SelectField } from '../ui/controls';

const fields = [
  ['showContent', 'Paket içeriği'],
  ['showWarning', 'Uyarı metni'],
  ['showOrderNo', 'Sipariş no'],
] as const satisfies readonly (readonly [keyof BarcodeOptions, string])[];

export function BarcodeOptionFields({ value, onChange }: { value: BarcodeOptions; onChange: (value: BarcodeOptions) => void }) {
  return fields.map(([name, label]) => (
    <SelectField key={name} label={label} value={value[name] === null ? '' : String(value[name])} onChange={(event) => onChange({ ...value, [name]: event.target.value === '' ? null : event.target.value === 'true' })}>
      <option value="">Varsayılan</option>
      <option value="true">Göster</option>
      <option value="false">Gizle</option>
    </SelectField>
  ));
}
