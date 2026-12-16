import { Button } from '../../ui/Button'
import { Sheet } from '../../ui/Sheet'
import { avatarName } from './avatars'
import { Portrait } from './Portrait'

/** The last word before a guess: wrong means out of this hand. */
export function GuessConfirm({ avatar, onConfirm, onCancel }: { avatar: string; onConfirm: () => void; onCancel: () => void }) {
  return (
    <Sheet title="Tahminin" onClose={onCancel}>
      <div className="flex justify-center">
        <Portrait id={avatar} size={120} />
      </div>
      <p className="text-center">{`${avatarName(avatar)} olduğunu tahmin ediyorsun. Yanlışsa bu elden elenirsin.`}</p>
      <div className="grid grid-cols-2 gap-2">
        <Button onClick={onCancel}>Vazgeç</Button>
        <Button variant="primary" onClick={onConfirm}>
          Tahmin et
        </Button>
      </div>
    </Sheet>
  )
}
