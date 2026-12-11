import { useRef, useState } from 'react'
import { Button } from '../../ui/Button'
import { useCountdown } from '../useCountdown'
import { useGameAction } from '../useGameAction'
import { loadDraft, saveDraft } from './draft'
import { DrawingView } from './DrawingView'
import { Note, Sentence } from './Prompt'
import { StepTimer } from './StepTimer'
import type { CizView } from './types'
import { useFitSquare } from './useFitSquare'
import { useScreenColumn } from './useScreenColumn'
import { useAutoSubmit, useSubmit } from './useSubmit'

const MAX = 80

/** Writing the first sentence, or saying what a drawing shows. */
export function WriteStep({ view }: { view: CizView }) {
  const task = view.task!
  const act = useGameAction()
  const submit = useSubmit(view)
  const left = useCountdown(view.remainingMs ?? 0, view)
  const root = useRef<HTMLDivElement>(null)
  const height = useScreenColumn(root, 420)
  const box = useRef<HTMLDivElement>(null)
  const side = useFitSquare(box)

  const [text, setText] = useState(() => loadDraft<string>(view.gameId, view.step) ?? task.text ?? '')
  const change = (value: string) => {
    setText(value)
    saveDraft(view.gameId, view.step, value)
  }
  // A new idea from the server goes straight into the box.
  const [idea, setIdea] = useState(task.idea)
  if (task.idea !== idea) {
    setIdea(task.idea)
    if (task.idea) change(task.idea)
  }

  const clean = text.replace(/\s+/g, ' ').trim()
  useAutoSubmit(view, left, () => (clean ? { text: clean } : null), submit)

  const first = task.kind === 'write'
  const prompt = task.prompt
  const heading = first ? 'Bir cümle yaz' : task.redo ? 'Bu cümleyi kendi sözlerinle yeniden yaz' : 'Bu çizim ne?'

  return (
    <div ref={root} className="flex flex-col gap-3" style={{ height }}>
      <StepTimer view={view} left={left} />
      <h2 className="text-2xl font-bold">{heading}</h2>
      {task.promptSkipped && <Note>Önceki adım boş kaldı</Note>}

      <div ref={box} className="flex min-h-0 flex-1 flex-col items-center justify-center">
        {prompt?.kind === 'drawing' && prompt.drawingId ? (
          <div style={{ width: side ?? '100%' }}>
            <DrawingView id={prompt.drawingId} label="Tahmin edilecek çizim" />
          </div>
        ) : prompt?.text ? (
          <div className="w-full">
            <Sentence big>{prompt.text}</Sentence>
          </div>
        ) : (
          <p className="text-center text-ink-soft">Sonraki kişi senin cümleni çizecek. Kısa ve çizilebilir bir şey yaz.</p>
        )}
      </div>

      <form
        className="flex flex-col gap-2"
        onSubmit={(e) => {
          e.preventDefault()
          if (clean) void submit({ text: clean })
        }}
      >
        <label className="flex flex-col gap-1">
          <span className="flex justify-between text-sm font-semibold">
            {first ? 'Cümlen' : 'Tahminin'}
            <span aria-hidden="true" className="font-normal text-ink-soft tabular-nums">{`${text.length}/${MAX}`}</span>
          </span>
          <input
            value={text}
            maxLength={MAX}
            onChange={(e) => change(e.target.value)}
            enterKeyHint="done"
            autoComplete="off"
            placeholder={first ? 'Penguen sörf yapıyor…' : 'Bence bu…'}
            className="min-h-12 rounded-[10px] border-2 border-ink bg-card px-3 text-lg"
          />
        </label>
        <div className="flex gap-2">
          {first && (
            <Button className="flex-1" onClick={() => act('idea', { step: view.step })}>
              Fikir ver
            </Button>
          )}
          <Button type="submit" variant="primary" className="flex-1" disabled={!clean}>
            Bitti
          </Button>
        </div>
      </form>
    </div>
  )
}
