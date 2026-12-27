import { z } from 'zod';

// CSP eval kullandırmaz.
z.config({ jitless: true });

const required = 'Bu alan zorunlu.';
const choose = 'Seçim yapın.';

export function normalizePhone(value: string): string {
  let compact = value.replace(/[ ()./-]/g, '');
  if (compact.startsWith('+90')) compact = compact.slice(3);
  else if (compact.length === 12 && compact.startsWith('90')) compact = compact.slice(2);
  return compact.length === 11 && compact.startsWith('0') ? compact.slice(1) : compact;
}

const words = (value: string) => value.split(/\s+/).filter(Boolean).length;
const optional = (value: string) => value.trim() === '';

const phone = z
  .string()
  .trim()
  .min(1, required)
  .refine((value) => value === '' || /^\d{10}$/.test(normalizePhone(value)), '10 haneli numara girin.');
const email = z
  .string()
  .trim()
  .max(255, 'En fazla 255 karakter.')
  .refine((value) => optional(value) || /^[^\s@]+@[^\s@.]+(\.[^\s@.]+)+$/.test(value), 'E-posta geçersiz.');
const taxNumber = z.string().refine((value) => optional(value) || /^\d{10,11}$/.test(value.trim()), '10 veya 11 hane olmalı.');
const address = z.string().trim().min(1, required).min(10, '10-512 karakter olmalı.').max(512, '10-512 karakter olmalı.');
const place = z.number({ error: choose }).int().positive(choose);
const shortName = z.string().trim().min(1, required).max(255, 'En fazla 255 karakter.');
const partyName = z.string().trim().min(1, required).min(5, '5-255 karakter olmalı.').max(255, '5-255 karakter olmalı.');

const party = z.object({
  name: partyName,
  email,
  phone,
  taxNumber,
  taxPlace: z.string().trim().max(20, 'En fazla 20 karakter.'),
  address,
  stateId: place,
  cityId: place,
});

const pack = z.object({
  desi: z
    .string()
    .trim()
    .min(1, required)
    .refine((value) => value === '' || (/^\d+([.,]\d+)?$/.test(value) && Number(value.replace(',', '.')) > 0), 'Sıfırdan büyük bir sayı girin.'),
  content: z.string(),
  barcode: z.string(),
});

const buyer = party.extend({ name: partyName.refine((value) => words(value) !== 1 || value.length < 5, 'Ad ve soyad girin.') });
const packages = z.array(pack).min(1, 'En az bir paket ekleyin.');

export const shipmentSchema = z.discriminatedUnion('source', [
  z.object({ source: z.literal('warehouse'), warehouseId: place, sender: z.unknown(), buyer, packages }),
  z.object({ source: z.literal('custom'), warehouseId: z.unknown(), sender: party, buyer, packages }),
]);

export const warehouseSchema = z.object({
  name: shortName,
  contactName: shortName,
  contactPhone: phone,
  address,
  stateId: place,
  cityId: place,
  taxNumber,
  isMain: z.boolean(),
});

export const webhookSchema = z.object({
  name: shortName,
  url: z
    .string()
    .trim()
    .min(1, required)
    .max(2048, 'Adres çok uzun.')
    .refine((value) => value === '' || (URL.canParse(value) && new URL(value).protocol === 'https:'), 'Herkese açık bir https adresi girin.'),
  eventType: z.string().min(1, choose),
  isActive: z.boolean(),
});

const wholeNumber = (min: number, max: number) => {
  const message = `${min}-${max} arasında olmalı.`;
  return z.number({ error: message }).int(message).min(min, message).max(max, message);
};

export const settingsSchema = z.object({
  theme: z.enum(['system', 'light', 'dark']),
  timeoutSeconds: wholeNumber(5, 120),
  defaultWarehouseId: z.number().nullable(),
  defaultPrinter: z.string().nullable(),
  printCopies: wholeNumber(1, 20),
  barcode: z.object({ showContent: z.boolean().nullable(), showWarning: z.boolean().nullable(), showOrderNo: z.boolean().nullable() }),
  checkUpdatesOnStart: z.boolean(),
  logRetentionDays: wholeNumber(1, 90),
});
