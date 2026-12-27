const locale = 'tr-TR';
const date = new Intl.DateTimeFormat(locale, { dateStyle: 'short' });
const dateTime = new Intl.DateTimeFormat(locale, { dateStyle: 'short', timeStyle: 'short' });
const currency = new Intl.NumberFormat(locale, { style: 'currency', currency: 'TRY', minimumFractionDigits: 2, maximumFractionDigits: 4 });
const decimal = new Intl.NumberFormat(locale, { maximumFractionDigits: 4 });
const integer = new Intl.NumberFormat(locale);

export const empty = '-';

export function formatMoney(value: string | null | undefined): string {
  return value ? currency.format(value as Intl.StringNumericLiteral) : empty;
}

export function formatDecimal(value: string | null | undefined): string {
  return value ? decimal.format(value as Intl.StringNumericLiteral) : empty;
}

export function formatCount(value: number): string {
  return integer.format(value);
}

function formatWith(formatter: Intl.DateTimeFormat, value: string | null | undefined): string {
  if (!value) return empty;
  const time = new Date(value);
  return Number.isNaN(time.getTime()) ? empty : formatter.format(time);
}

export const formatDate = (value: string | null | undefined) => formatWith(date, value);
export const formatDateTime = (value: string | null | undefined) => formatWith(dateTime, value);

export function formatBytes(value: number): string {
  return value < 1024 * 1024 ? `${decimal.format(Math.round(value / 102.4) / 10)} KB` : `${decimal.format(Math.round(value / 104857.6) / 10)} MB`;
}

export function formatPhone(value: string | null | undefined): string {
  if (!value) return empty;
  return /^\d{10}$/.test(value) ? `0${value.slice(0, 3)} ${value.slice(3, 6)} ${value.slice(6, 8)} ${value.slice(8)}` : value;
}

export function fold(value: string): string {
  return value.trim().normalize('NFD').replace(/\p{Mn}/gu, '').replace(/[Iı]/g, 'i').toLowerCase();
}
