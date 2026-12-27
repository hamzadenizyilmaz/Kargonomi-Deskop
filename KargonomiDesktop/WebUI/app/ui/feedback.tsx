import { useEffect, useId, useRef, useState, type ReactNode } from 'react';
import type { StatusGroup } from '../lib/contracts';
import { toAppError } from '../lib/bridge';
import { Button, Icon, IconButton } from './controls';
import type { IconName } from './icons';
import { ToastContext, type ToastKind } from './toast';

export function Loading({ label = 'Yükleniyor...' }: { label?: string }) {
  return (
    <div className="state" role="status">
      <Icon name="loading" spin />
      <p>{label}</p>
    </div>
  );
}

export function Empty({ message, children }: { message: string; children?: ReactNode }) {
  return (
    <div className="state">
      <p>{message}</p>
      {children}
    </div>
  );
}

export function ErrorView({ error, onRetry, compact = false }: { error: unknown; onRetry?: () => void; compact?: boolean }) {
  const { code, message, detail, correlationId } = toAppError(error);
  const title = detail?.contextMessage ?? message;
  return (
    <div className={compact ? 'error-view error-compact' : 'error-view'} role="alert">
      <Icon name="error" />
      <div>
        <p className="error-title">{title}</p>
        <p>
          {title !== message && `${message} `}
          <code>{code}</code>
        </p>
        {detail && (
          <details>
            <summary>Ayrıntı</summary>
            <dl className="facts">
              <dt>Öneri</dt>
              <dd>{detail.userAction}</dd>
              {detail.apiMessage && (
                <>
                  <dt>API mesajı</dt>
                  <dd>{detail.apiMessage}</dd>
                </>
              )}
              {detail.httpStatus !== null && (
                <>
                  <dt>HTTP</dt>
                  <dd>{detail.httpStatus}</dd>
                </>
              )}
              {Object.entries(detail.fieldErrors).map(([field, messages]) => (
                <div key={field} className="facts-row">
                  <dt>{field}</dt>
                  <dd>{messages.join(' ')}</dd>
                </div>
              ))}
              {detail.contextCode !== code && (
                <>
                  <dt>İşlem kodu</dt>
                  <dd>{detail.contextCode}</dd>
                </>
              )}
              <dt>İzleme no</dt>
              <dd>{correlationId}</dd>
            </dl>
          </details>
        )}
      </div>
      {onRetry && detail?.retryable !== false && (
        <Button icon="refresh" onClick={onRetry}>
          Tekrar Dene
        </Button>
      )}
    </div>
  );
}

const statusIcons: Record<StatusGroup, IconName> = {
  draft: 'draft',
  active: 'shipments',
  delivered: 'success',
  problem: 'warning',
  cancelled: 'cancel',
  unknown: 'info',
};

export function StatusTag({ group, label }: { group: StatusGroup; label: string }) {
  return (
    <span className={`status status-${group}`}>
      <Icon name={statusIcons[group]} />
      {label}
    </span>
  );
}

export function Notice({ kind, children }: { kind: 'info' | 'warning' | 'success'; children: ReactNode }) {
  return (
    <div className={`notice notice-${kind}`} role="status">
      <Icon name={kind} />
      <div>{children}</div>
    </div>
  );
}

interface DialogProps {
  title: string;
  onClose: () => void;
  locked?: boolean;
  wide?: boolean;
  children: ReactNode;
}

export function Dialog({ title, onClose, locked = false, wide = false, children }: DialogProps) {
  const ref = useRef<HTMLDialogElement>(null);
  const titleId = useId();
  useEffect(() => {
    const dialog = ref.current;
    dialog?.showModal();
    return () => dialog?.close();
  }, []);
  return (
    <dialog
      ref={ref}
      className={wide ? 'dialog dialog-wide' : 'dialog'}
      aria-labelledby={titleId}
      onCancel={(event) => {
        event.preventDefault();
        if (!locked) onClose();
      }}
    >
      <header>
        <h2 id={titleId}>{title}</h2>
        <IconButton icon="close" label="Kapat" onClick={onClose} disabled={locked} />
      </header>
      {children}
    </dialog>
  );
}

interface ConfirmProps {
  title: string;
  message: string;
  confirmLabel: string;
  danger?: boolean;
  busy: boolean;
  error: unknown;
  onConfirm: () => void;
  onClose: () => void;
}

export function Confirm({ title, message, confirmLabel, danger = false, busy, error, onConfirm, onClose }: ConfirmProps) {
  return (
    <Dialog title={title} onClose={onClose} locked={busy}>
      <div className="dialog-body">
        <p>{message}</p>
        {error !== null && <ErrorView error={error} compact />}
      </div>
      <footer>
        <Button onClick={onClose} disabled={busy}>
          Vazgeç
        </Button>
        <Button kind={danger ? 'danger' : 'primary'} busy={busy} onClick={onConfirm}>
          {confirmLabel}
        </Button>
      </footer>
    </Dialog>
  );
}

const toastDurationMs = 5000;

export function ToastProvider({ children }: { children: ReactNode }) {
  const [toast, setToast] = useState<{ id: number; kind: ToastKind; message: string } | null>(null);
  const nextId = useRef(0);
  const [show] = useState(() => (message: string, kind: ToastKind = 'success') => {
    nextId.current += 1;
    setToast({ id: nextId.current, kind, message });
  });
  useEffect(() => {
    if (!toast || toast.kind === 'error') return undefined;
    const timer = setTimeout(() => setToast(null), toastDurationMs);
    return () => clearTimeout(timer);
  }, [toast]);
  return (
    <ToastContext value={show}>
      {children}
      <div className="toast-area" role="status" aria-live="polite">
        {toast && (
          <div key={toast.id} className={`toast toast-${toast.kind}`}>
            <Icon name={toast.kind} />
            <span>{toast.message}</span>
            <IconButton icon="close" label="Bildirimi kapat" onClick={() => setToast(null)} />
          </div>
        )}
      </div>
    </ToastContext>
  );
}
