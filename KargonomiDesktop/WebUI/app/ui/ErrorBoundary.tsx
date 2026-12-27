import { Component, type ReactNode } from 'react';
import { AppError, call } from '../lib/bridge';
import { ErrorView } from './feedback';

interface Props {
  resetKey: string;
  children: ReactNode;
}

export class ErrorBoundary extends Component<Props, { failedKey: string | null }> {
  override state: { failedKey: string | null } = { failedKey: null };

  static getDerivedStateFromError(): { failedKey: string } {
    return { failedKey: '' };
  }

  static getDerivedStateFromProps(props: Props, state: { failedKey: string | null }): { failedKey: string | null } | null {
    if (state.failedKey === '') return { failedKey: props.resetKey };
    return state.failedKey !== null && state.failedKey !== props.resetKey ? { failedKey: null } : null;
  }

  override componentDidCatch(error: Error): void {
    reportError(error, this.props.resetKey);
  }

  override render(): ReactNode {
    return this.state.failedKey === null ? this.props.children : <ErrorView error={AppError.of('KGD-UI-001')} onRetry={() => this.setState({ failedKey: null })} />;
  }
}

export function reportError(error: unknown, location: string): void {
  const name = error instanceof Error ? error.name : 'Unknown';
  call('app.reportError', { code: 'KGD-UI-001', name, location: location.replace(/\/\d+/g, '/id') }).catch(() => undefined);
}
