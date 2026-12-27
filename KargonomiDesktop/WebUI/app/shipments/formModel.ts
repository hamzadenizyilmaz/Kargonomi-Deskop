import type { Party, PartyInput, Shipment, ShipmentInput } from '../lib/contracts';
import { normalizePhone } from '../lib/schemas';

export interface PartyValues {
  name: string;
  email: string;
  phone: string;
  taxNumber: string;
  taxPlace: string;
  address: string;
  stateId: number | null;
  cityId: number | null;
}

export interface ShipmentValues {
  source: 'warehouse' | 'custom';
  warehouseId: number | null;
  sender: PartyValues;
  buyer: PartyValues;
  packages: { desi: string; content: string; barcode: string }[];
}

export const emptyPackage = { desi: '', content: '', barcode: '' };
const emptyParty: PartyValues = { name: '', email: '', phone: '', taxNumber: '', taxPlace: '', address: '', stateId: null, cityId: null };

export function emptyShipment(warehouseId: number | null): ShipmentValues {
  return { source: 'warehouse', warehouseId, sender: emptyParty, buyer: emptyParty, packages: [emptyPackage] };
}

const text = (value: string) => value.trim() || null;

function partyInput(party: PartyValues): PartyInput {
  return {
    name: text(party.name),
    email: text(party.email),
    phone: normalizePhone(party.phone) || null,
    taxNumber: text(party.taxNumber),
    taxPlace: text(party.taxPlace),
    address: text(party.address),
    stateId: party.stateId,
    cityId: party.cityId,
  };
}

export function toInput(values: ShipmentValues): ShipmentInput {
  return {
    warehouseId: values.source === 'warehouse' ? values.warehouseId : null,
    sender: values.source === 'custom' ? partyInput(values.sender) : null,
    buyer: partyInput(values.buyer),
    packages: values.packages.map((item) => ({ desi: text(item.desi), content: text(item.content), barcode: text(item.barcode) })),
  };
}

function partyValues(party: PartyInput | null | undefined): PartyValues {
  return {
    name: party?.name ?? '',
    email: party?.email ?? '',
    phone: party?.phone ?? '',
    taxNumber: party?.taxNumber ?? '',
    taxPlace: party?.taxPlace ?? '',
    address: party?.address ?? '',
    stateId: party?.stateId ?? null,
    cityId: party?.cityId ?? null,
  };
}

export function fromInput(input: ShipmentInput): ShipmentValues {
  return {
    source: input.sender ? 'custom' : 'warehouse',
    warehouseId: input.warehouseId ?? null,
    sender: partyValues(input.sender),
    buyer: partyValues(input.buyer),
    packages: input.packages?.map((item) => ({ desi: item.desi ?? '', content: item.content ?? '', barcode: item.barcode ?? '' })) ?? [emptyPackage],
  };
}

export interface Place {
  stateId: number | null;
  cityId: number | null;
}

export function fromShipment(shipment: Shipment, senderPlace: Place, buyerPlace: Place): ShipmentValues {
  const party = (source: Party | null, place: Place) => partyValues({ ...source, ...place });
  return {
    source: shipment.warehouse ? 'warehouse' : 'custom',
    warehouseId: shipment.warehouse?.id ?? null,
    sender: shipment.warehouse ? emptyParty : party(shipment.sender, senderPlace),
    buyer: party(shipment.buyer, buyerPlace),
    packages: shipment.packages.length > 0 ? shipment.packages.map((item) => ({ desi: item.desi ?? '', content: item.content ?? '', barcode: item.barcode ?? '' })) : [emptyPackage],
  };
}
