export interface AppSettings {
  theme: ThemeMode;
  timeoutSeconds: number;
  defaultWarehouseId: number | null;
  defaultPrinter: string | null;
  printCopies: number;
  barcode: BarcodeOptions;
  checkUpdatesOnStart: boolean;
  logRetentionDays: number;
}

export interface BarcodeOptions {
  showContent: boolean | null;
  showWarning: boolean | null;
  showOrderNo: boolean | null;
}

export interface BarcodeRequest {
  shipmentId: number;
  options: BarcodeOptions | null;
}

export interface BarcodeView {
  documentId: string;
  shipmentId: number;
  pageCount: number;
  pageUrls: string[];
  sizeBytes: number;
}

export interface BootstrapView {
  version: string;
  credential: CredentialState;
  settings: AppSettings;
  settingsRecovered: boolean;
  statuses: StatusInfo[];
  webhookEvents: string[];
}

export interface BridgeError {
  contextCode: string;
  contextMessage: string;
  userAction: string;
  retryable: boolean;
  httpStatus: number | null;
  apiMessage: string | null;
  fieldErrors: Record<string, string[]>;
}

export interface CancellationResult {
  shipmentId: number;
  message: string;
}

export interface CitiesRequest {
  stateId: number;
  refresh: boolean;
}

export interface ConfirmPriceRequest {
  shipmentId: number;
  carrierId: number;
  expectedRawPrice: string | null;
}

export interface ConnectionView {
  connected: boolean;
  errorCode: string | null;
  message: string | null;
  latencyMs: number | null;
  checkedAt: string;
}

export interface CreateShipmentRequest {
  clientKey: string;
  shipment: ShipmentInput;
}

export type CredentialState = 'missing' | 'stored' | 'unreadable';

export interface CredentialView {
  state: CredentialState;
  changed: boolean;
}

export interface CreditView {
  amount: string;
  asOf: string;
}

export interface DashboardView {
  total: number;
  recent: Shipment[];
  counted: number;
  complete: boolean;
  distribution: StatusCount[];
  asOf: string;
  distributionAsOf: string | null;
}

export interface DiagnosticsView {
  appVersion: string;
  dotNetVersion: string;
  webViewVersion: string;
  osVersion: string;
  apiHost: string;
  credential: CredentialState;
  lastSuccessAt: string | null;
  lastLatencyMs: number | null;
  lastErrorCode: string | null;
  lastErrorAt: string | null;
  networkAvailable: boolean;
  logSizeBytes: number;
  requests: RequestTrace[];
}

export interface DocumentRequest {
  documentId: string;
}

export interface DraftInput {
  clientKey: string;
  shipment: ShipmentInput;
}

export interface DraftView {
  clientKey: string;
  shipment: ShipmentInput;
  savedAt: string;
}

export type ExportFormat = 'csv' | 'xlsx';

export interface ExportRequest {
  format: ExportFormat;
  query: ShipmentQuery;
}

export interface FrontendErrorRequest {
  code: string;
  name: string;
  location: string | null;
}

export interface IdRequest {
  id: number;
}

export interface Location {
  id: number;
  name: string;
}

export interface LocationListView {
  items: Location[];
  fromCache: boolean;
  asOf: string;
}

export type OfferState = 'priced' | 'outOfService' | 'automatic' | 'unavailable';

export interface PackageInput {
  desi?: string | null;
  content?: string | null;
  barcode?: string | null;
}

export interface Party {
  name: string | null;
  email: string | null;
  phone: string | null;
  phone2: string | null;
  taxNumber: string | null;
  taxPlace: string | null;
  address: string | null;
  state: string | null;
  city: string | null;
}

export interface PartyInput {
  name?: string | null;
  email?: string | null;
  phone?: string | null;
  taxNumber?: string | null;
  taxPlace?: string | null;
  address?: string | null;
  stateId?: number | null;
  cityId?: number | null;
}

export interface PendingRequest {
  clientKey: string;
}

export type PendingState = 'inFlight' | 'uncertain' | 'completed';

export interface PendingView {
  clientKey: string;
  buyerName: string;
  state: PendingState;
  startedAt: string;
  shipmentId: number | null;
}

export interface PriceOffer {
  carrierId: number;
  name: string;
  rawPrice: string | null;
  state: OfferState;
  amount: string | null;
  vat: VatBasis;
  isCheapest: boolean;
}

export interface PriceView {
  shipment: Shipment;
  offers: PriceOffer[];
  mixedVat: boolean;
  asOf: string;
}

export interface PrintItem {
  shipmentId: number;
  accepted: boolean;
  errorCode: string | null;
  message: string | null;
}

export interface PrintRequest {
  shipmentIds: number[];
  printer: string | null;
  copies: number;
  options: BarcodeOptions | null;
}

export interface PrintView {
  items: PrintItem[];
  printer: string;
}

export interface PrinterView {
  name: string;
  isDefault: boolean;
}

export type QueryScope = 'page' | 'all';

export interface ReconcileView {
  found: boolean;
  shipmentId: number | null;
}

export interface RequestTrace {
  at: string;
  operation: string;
  method: string;
  route: string;
  httpStatus: number | null;
  durationMs: number;
  attempts: number;
  errorCode: string | null;
  correlationId: string;
}

export interface SaveView {
  saved: boolean;
  fileName: string | null;
}

export interface ScanProgress {
  page: number;
  lastPage: number;
  loaded: number;
}

export interface ScanView {
  loaded: number;
  total: number;
  complete: boolean;
  asOf: string;
}

export interface Shipment {
  id: number;
  status: string;
  statusLabel: string;
  statusGroup: StatusGroup;
  actions: ShipmentActions;
  carrierOrderId: string | null;
  carrierBarcode: string | null;
  trackingCode: string | null;
  carrierName: string | null;
  orderBarcode: string | null;
  ecommerceOrderNo: string | null;
  ecommerceProvider: string | null;
  packageCount: number | null;
  estimatedPrice: string | null;
  realPrice: string | null;
  extraPrice: string | null;
  priceDifference: string | null;
  buyerName: string | null;
  createdAt: string | null;
  updatedAt: string | null;
  carrierCreatedAt: string | null;
  handedOverAt: string | null;
  deliveredAt: string | null;
  sender: Party | null;
  buyer: Party | null;
  warehouse: Warehouse | null;
  packages: ShipmentPackage[];
  totalDesi: string | null;
}

export interface ShipmentActions {
  edit: boolean;
  delete: boolean;
  price: boolean;
  cancel: boolean;
  barcode: boolean;
}

export interface ShipmentInput {
  warehouseId?: number | null;
  sender?: PartyInput | null;
  buyer?: PartyInput | null;
  packages?: PackageInput[] | null;
}

export interface ShipmentListView {
  items: Shipment[];
  scope: QueryScope;
  page: number;
  lastPage: number;
  matched: number;
  total: number;
  asOf: string;
  carriers: string[];
}

export interface ShipmentPackage {
  desi: string | null;
  realDesi: string | null;
  barcode: string | null;
  content: string | null;
}

export interface ShipmentPreview {
  shipment: ShipmentInput;
  packageCount: number;
  totalDesi: string;
  senderPlace: string | null;
  buyerPlace: string;
}

export interface ShipmentQuery {
  scope: QueryScope;
  page: number;
  search: string | null;
  status: string | null;
  carrier: string | null;
  warehouseId: number | null;
  from: string | null;
  to: string | null;
  sort: ShipmentSort;
  descending: boolean;
}

export type ShipmentSort = 'created' | 'id' | 'buyer' | 'status' | 'carrier' | 'price';

export interface StatesRequest {
  refresh: boolean;
}

export interface StatusCount {
  status: string;
  label: string;
  group: StatusGroup;
  count: number;
}

export type StatusGroup = 'draft' | 'active' | 'delivered' | 'problem' | 'cancelled' | 'unknown';

export interface StatusInfo {
  code: string;
  label: string;
  group: StatusGroup;
}

export interface TextRequest {
  text: string;
}

export type ThemeMode = 'system' | 'light' | 'dark';

export type UpdatePhase = 'upToDate' | 'available' | 'ready';

export interface UpdateShipmentRequest {
  id: number;
  shipment: ShipmentInput;
}

export interface UpdateView {
  phase: UpdatePhase;
  nextVersion: string | null;
  notes: string | null;
  releaseUrl: string | null;
  canInstall: boolean;
}

export interface UpdateWebhookRequest {
  id: number;
  webhook: WebhookInput;
}

export interface UrlRequest {
  url: string;
}

export type VatBasis = 'excluded' | 'included' | 'unspecified';

export interface Warehouse {
  id: number;
  name: string;
  isMain: boolean;
  contactName: string | null;
  contactPhone: string | null;
  state: string | null;
  city: string | null;
  address: string | null;
  taxNumber: string | null;
  taxPlace: string | null;
}

export interface WarehouseInput {
  name?: string | null;
  isMain: boolean;
  contactName?: string | null;
  contactPhone?: string | null;
  address?: string | null;
  stateId?: number | null;
  cityId?: number | null;
  taxNumber?: string | null;
}

export interface WarehouseListView {
  items: Warehouse[];
  derived: boolean;
}

export interface Webhook {
  id: number;
  name: string;
  url: string;
  eventType: string;
  isActive: boolean;
}

export interface WebhookInput {
  name?: string | null;
  url?: string | null;
  eventType?: string | null;
  isActive: boolean;
}

export interface Operations {
  'account.credit': { request: undefined; result: CreditView };
  'app.bootstrap': { request: undefined; result: BootstrapView };
  'app.copy': { request: TextRequest; result: null };
  'app.openUrl': { request: UrlRequest; result: null };
  'app.reportError': { request: FrontendErrorRequest; result: null };
  'barcode.load': { request: BarcodeRequest; result: BarcodeView };
  'barcode.print': { request: PrintRequest; result: PrintView };
  'barcode.save': { request: DocumentRequest; result: SaveView };
  'connection.test': { request: undefined; result: ConnectionView };
  'credentials.prompt': { request: undefined; result: CredentialView };
  'credentials.remove': { request: undefined; result: CredentialView };
  'dashboard.get': { request: undefined; result: DashboardView };
  'diagnostics.copy': { request: undefined; result: null };
  'diagnostics.get': { request: undefined; result: DiagnosticsView };
  'diagnostics.save': { request: undefined; result: SaveView };
  'draft.clear': { request: undefined; result: null };
  'draft.get': { request: undefined; result: DraftView | null };
  'draft.save': { request: DraftInput; result: null };
  'locations.cities': { request: CitiesRequest; result: LocationListView };
  'locations.clearCache': { request: undefined; result: null };
  'locations.states': { request: StatesRequest; result: LocationListView };
  'logs.clear': { request: undefined; result: null };
  'logs.open': { request: undefined; result: null };
  'pending.dismiss': { request: PendingRequest; result: null };
  'pending.list': { request: undefined; result: PendingView[] };
  'pending.reconcile': { request: PendingRequest; result: ReconcileView };
  'pricing.compare': { request: IdRequest; result: PriceView };
  'pricing.confirm': { request: ConfirmPriceRequest; result: Shipment };
  'printers.list': { request: undefined; result: PrinterView[] };
  'settings.save': { request: AppSettings; result: AppSettings };
  'shipments.cancel': { request: IdRequest; result: CancellationResult };
  'shipments.create': { request: CreateShipmentRequest; result: Shipment };
  'shipments.delete': { request: IdRequest; result: null };
  'shipments.export': { request: ExportRequest; result: SaveView };
  'shipments.get': { request: IdRequest; result: Shipment };
  'shipments.preview': { request: ShipmentInput; result: ShipmentPreview };
  'shipments.query': { request: ShipmentQuery; result: ShipmentListView };
  'shipments.scan': { request: undefined; result: ScanView };
  'shipments.update': { request: UpdateShipmentRequest; result: Shipment };
  'updates.check': { request: undefined; result: UpdateView };
  'updates.download': { request: undefined; result: UpdateView };
  'updates.install': { request: undefined; result: null };
  'warehouses.create': { request: WarehouseInput; result: null };
  'warehouses.list': { request: undefined; result: WarehouseListView };
  'webhooks.create': { request: WebhookInput; result: null };
  'webhooks.delete': { request: IdRequest; result: null };
  'webhooks.get': { request: IdRequest; result: Webhook };
  'webhooks.list': { request: undefined; result: Webhook[] };
  'webhooks.update': { request: UpdateWebhookRequest; result: null };
}

export interface BridgeEvents {
  'network.changed': boolean;
  'shipments.scanProgress': ScanProgress;
  'updates.progress': number;
}
