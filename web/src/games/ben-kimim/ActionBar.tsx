import { Button } from '../../ui/Button'

/** My turn: skip, or start a guess. While picking, it asks for the person and offers a way back. */
export function ActionBar({
  picking,
  onSkip,
  onGuess,
  onCancel,
}: {
  picking: boolean
  onSkip: () => void
  onGuess: () => void
  onCancel: () => void
}) {
  if (picking)
    return (
      <div className="flex items-center gap-2 rounded-2xl border-2 border-ink bg-mustard px-3 py-2">
        <p className="flex-1 font-semibold">Kim olduğunu düşünüyorsan ona dokun</p>
        <Button onClick={onCancel}>Vazgeç</Button>
      </div>
    )
  return (
    <div className="grid grid-cols-2 gap-2">
      <Button onClick={onSkip}>Atla</Button>
      <Button variant="primary" onClick={onGuess}>
        Tahmin et
      </Button>
    </div>
  )
}
