/** Wordmark: the name set like a game-box lid, slightly tilted. */
export function Logo({ size = 'lg' }: { size?: 'lg' | 'sm' }) {
  const big = size === 'lg'
  return (
    <div className={`inline-flex items-end gap-2 ${big ? '' : 'scale-90 origin-left'}`}>
      <span
        aria-hidden
        className={`piece grid place-items-center bg-brick font-display font-black text-card ${big ? 'h-14 w-14 -rotate-6 text-3xl' : 'h-9 w-9 -rotate-6 text-lg'}`}
      >
        F
      </span>
      <span className={`font-display font-black tracking-tight ${big ? 'text-4xl' : 'text-2xl'}`}>Fun Box</span>
    </div>
  )
}
