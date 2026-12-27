import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import { useId, type ButtonHTMLAttributes, type InputHTMLAttributes, type ReactNode, type Ref, type SelectHTMLAttributes, type TextareaHTMLAttributes } from 'react';
import { icons, type IconName } from './icons';

export function Icon({ name, spin = false }: { name: IconName; spin?: boolean }) {
  return <FontAwesomeIcon icon={icons[name]} spin={spin} aria-hidden />;
}

type ButtonKind = 'primary' | 'secondary' | 'danger';

interface ButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  kind?: ButtonKind;
  icon?: IconName;
  busy?: boolean;
}

export function Button({ kind = 'secondary', icon, busy = false, disabled, children, type = 'button', className = '', ...rest }: ButtonProps) {
  return (
    <button {...rest} type={type} className={`button button-${kind} ${className}`} disabled={disabled === true || busy} aria-busy={busy}>
      {busy ? <Icon name="loading" spin /> : icon && <Icon name={icon} />}
      <span>{children}</span>
    </button>
  );
}

interface IconButtonProps extends Omit<ButtonHTMLAttributes<HTMLButtonElement>, 'children'> {
  icon: IconName;
  label: string;
  busy?: boolean;
}

export function IconButton({ icon, label, busy = false, disabled, className = '', ...rest }: IconButtonProps) {
  return (
    <button {...rest} type="button" className={`icon-button ${className}`} title={label} aria-label={label} disabled={disabled === true || busy}>
      <Icon name={busy ? 'loading' : icon} spin={busy} />
    </button>
  );
}

interface FieldProps {
  label: string;
  error?: string | undefined;
  required?: boolean;
  wide?: boolean;
  children: (control: { id: string; 'aria-invalid': boolean; 'aria-describedby': string | undefined; 'aria-required': boolean }) => ReactNode;
}

export function Field({ label, error, required = false, wide = false, children }: FieldProps) {
  const id = useId();
  return (
    <div className={wide ? 'field field-wide' : 'field'}>
      <label htmlFor={id}>
        {label}
        {!required && <span className="field-optional"> (isteğe bağlı)</span>}
      </label>
      {children({ id, 'aria-invalid': error !== undefined, 'aria-describedby': error ? `${id}-error` : undefined, 'aria-required': required })}
      {error && (
        <p id={`${id}-error`} className="field-error" role="alert">
          {error}
        </p>
      )}
    </div>
  );
}

type Shared = Pick<FieldProps, 'label' | 'error' | 'required' | 'wide'>;

export function TextField({ label, error, required, wide, ref, ...input }: Shared & InputHTMLAttributes<HTMLInputElement> & { ref?: Ref<HTMLInputElement> }) {
  return (
    <Field label={label} error={error} required={required ?? false} wide={wide ?? false}>
      {(control) => <input autoComplete="off" {...input} {...control} ref={ref} className="input" />}
    </Field>
  );
}

export function TextAreaField({ label, error, required, wide, ref, ...input }: Shared & TextareaHTMLAttributes<HTMLTextAreaElement> & { ref?: Ref<HTMLTextAreaElement> }) {
  return (
    <Field label={label} error={error} required={required ?? false} wide={wide ?? false}>
      {(control) => <textarea rows={2} {...input} {...control} ref={ref} className="input" />}
    </Field>
  );
}

export function SelectField({ label, error, required, wide, ref, children, ...input }: Shared & SelectHTMLAttributes<HTMLSelectElement> & { ref?: Ref<HTMLSelectElement> }) {
  return (
    <Field label={label} error={error} required={required ?? true} wide={wide ?? false}>
      {(control) => (
        <select {...input} {...control} ref={ref} className="input">
          {children}
        </select>
      )}
    </Field>
  );
}

export function CheckField({ label, ref, ...input }: { label: string; ref?: Ref<HTMLInputElement> } & InputHTMLAttributes<HTMLInputElement>) {
  return (
    <label className="check">
      <input {...input} ref={ref} type="checkbox" />
      <span>{label}</span>
    </label>
  );
}
