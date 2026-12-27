import type { BridgeError, BridgeEvents, Operations } from './contracts';
import { errorMessages, type ErrorCode } from './errors';

export type Operation = keyof Operations;
type Request<T extends Operation> = Operations[T]['request'];
type Result<T extends Operation> = Operations[T]['result'];

interface HostWebView {
  postMessage(message: string): void;
  addEventListener(type: 'message', listener: (event: MessageEvent<unknown>) => void): void;
}

declare global {
  interface Window {
    chrome?: { webview?: HostWebView };
  }
}

interface BridgeResponse {
  type: 'response';
  requestId: string;
  correlationId: string;
  operation: string;
  success: boolean;
  errorCode: string | null;
  message: string | null;
  result: unknown;
  error: BridgeError | null;
}

const defaultTimeoutMs = 6 * 60_000;
const interactiveTimeoutMs = 31 * 60_000;
const interactive: ReadonlySet<Operation> = new Set<Operation>([
  'credentials.prompt',
  'diagnostics.save',
  'updates.download',
  'shipments.query',
  'shipments.scan',
  'shipments.export',
  'barcode.save',
  'barcode.print',
]);

export class AppError extends Error {
  override readonly name = 'AppError';
  readonly code: string;
  readonly correlationId: string | null;
  readonly detail: BridgeError | null;

  constructor(code: string, message: string, correlationId: string | null = null, detail: BridgeError | null = null) {
    super(message);
    this.code = code;
    this.correlationId = correlationId;
    this.detail = detail;
  }

  static of(code: ErrorCode): AppError {
    return new AppError(code, errorMessages[code]);
  }
}

interface Pending {
  resolve: (value: unknown) => void;
  reject: (reason: Error) => void;
}

const pending = new Map<string, Pending>();
const listeners = new Map<keyof BridgeEvents, Set<(data: never) => void>>();
let attached: HostWebView | undefined;

function isObject(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null;
}

function isResponse(value: Record<string, unknown>): value is Record<string, unknown> & BridgeResponse {
  return value.type === 'response' && typeof value.requestId === 'string' && typeof value.success === 'boolean';
}

function receive(event: MessageEvent<unknown>): void {
  const message = event.data;
  if (!isObject(message)) return;
  if (message.type === 'event' && typeof message.name === 'string') {
    listeners.get(message.name as keyof BridgeEvents)?.forEach((listener) => {
      listener(message.data as never);
    });
    return;
  }
  if (!isResponse(message)) return;
  const waiting = pending.get(message.requestId);
  if (!waiting) return;
  if (message.success) waiting.resolve(message.result);
  else waiting.reject(new AppError(message.errorCode ?? 'KGD-UNK-001', message.message ?? errorMessages['KGD-UNK-001'], message.correlationId, message.error));
}

function host(): HostWebView {
  const webview = window.chrome?.webview;
  if (!webview) throw AppError.of('KGD-IPC-001');
  if (attached !== webview) {
    webview.addEventListener('message', receive);
    attached = webview;
  }
  return webview;
}

export function call<T extends Operation>(
  operation: T,
  ...[payload, signal]: Request<T> extends undefined ? [payload?: undefined, signal?: AbortSignal] : [payload: Request<T>, signal?: AbortSignal]
): Promise<Result<T>> {
  return new Promise<Result<T>>((resolve, reject) => {
    const webview = host();
    const requestId = crypto.randomUUID();
    const send = (type: 'request' | 'cancel') =>
      webview.postMessage(
        JSON.stringify(type === 'cancel' ? { version: 1, type, requestId } : { version: 1, type, requestId, correlationId: crypto.randomUUID(), operation, payload }),
      );
    const finish = () => {
      clearTimeout(timer);
      signal?.removeEventListener('abort', abort);
      pending.delete(requestId);
    };
    const abort = () => send('cancel');
    const timer = setTimeout(
      () => {
        finish();
        send('cancel');
        reject(AppError.of('KGD-IPC-001'));
      },
      interactive.has(operation) ? interactiveTimeoutMs : defaultTimeoutMs,
    );
    pending.set(requestId, {
      resolve: (value) => {
        finish();
        resolve(value as Result<T>);
      },
      reject: (reason) => {
        finish();
        reject(reason);
      },
    });
    signal?.addEventListener('abort', abort, { once: true });
    send('request');
    if (signal?.aborted) abort();
  });
}

export function subscribe<T extends keyof BridgeEvents>(name: T, listener: (data: BridgeEvents[T]) => void): () => void {
  const set = listeners.get(name) ?? new Set();
  listeners.set(name, set);
  set.add(listener);
  host();
  return () => {
    set.delete(listener);
  };
}

export function toAppError(error: unknown): AppError {
  return error instanceof AppError ? error : AppError.of('KGD-UNK-001');
}
