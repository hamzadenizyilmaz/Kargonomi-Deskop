import { createContext, use } from 'react';
import { toAppError } from '../lib/bridge';

export type ToastKind = 'success' | 'info' | 'error';
export type ShowToast = (message: string, kind?: ToastKind) => void;

export const ToastContext = createContext<ShowToast>(() => undefined);

export const useToast = () => use(ToastContext);

export function useErrorToast(): (error: unknown) => void {
  const show = useToast();
  return (error) => {
    const { code, message, detail } = toAppError(error);
    show(`${detail?.contextMessage ?? message} (${code})`, 'error');
  };
}
