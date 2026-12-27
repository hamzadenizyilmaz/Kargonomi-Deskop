import { useMutation, type MutateOptions, type UseMutationOptions } from '@tanstack/react-query';
import { useRef } from 'react';

export function useAction<TData, TVariables = void>(options: UseMutationOptions<TData, Error, TVariables>) {
  const running = useRef(false);
  const mutation = useMutation<TData, Error, TVariables>({
    ...options,
    onSettled: (...result) => {
      running.current = false;
      return options.onSettled?.(...result);
    },
  });
  const mutate = (variables: TVariables, callbacks: MutateOptions<TData, Error, TVariables> = {}) => {
    if (running.current) return;
    running.current = true;
    mutation.mutate(variables, callbacks);
  };
  return { ...mutation, mutate };
}
