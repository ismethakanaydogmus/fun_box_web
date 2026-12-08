import type { ButtonHTMLAttributes } from 'react'

type Variant = 'primary' | 'danger' | 'plain'

const variants: Record<Variant, string> = {
  primary: 'bg-felt text-card',
  danger: 'bg-brick text-card',
  plain: 'bg-card text-ink',
}

export function Button({
  variant = 'plain',
  className = '',
  ...props
}: ButtonHTMLAttributes<HTMLButtonElement> & { variant?: Variant }) {
  return (
    <button
      type="button"
      {...props}
      className={`piece press inline-flex min-h-12 items-center justify-center gap-2 rounded-[10px] px-5 font-semibold disabled:cursor-not-allowed disabled:opacity-50 ${variants[variant]} ${className}`}
    />
  )
}
