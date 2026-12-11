import { useEffect, useReducer, useRef, useState } from 'react'
import { Button } from '../../ui/Button'
import { Sheet } from '../../ui/Sheet'
import { useCountdown } from '../useCountdown'
import { isBlank, padReducer, type Pad } from './drawing'
import { DrawingView } from './DrawingView'
import { DrawPad } from './DrawPad'
import type { Op } from './types'
import { loadDraft, saveDraft } from './draft'
import { Note } from './Prompt'
import { StepTimer } from './StepTimer'
import { Toolbar, type Tool } from './Toolbar'
import type { CizView } from './types'
import { useFitSquare } from './useFitSquare'
import { useScreenColumn } from './useScreenColumn'
import { useAutoSubmit, useSubmit } from './useSubmit'

const EMPTY: Pad = { ops: [], undone: [] }

/** Drawing the sentence that came to you (or drawing again a drawing, if the step before was left empty). */
export function DrawStep({ view }: { view: CizView }) {
  const task = view.task!
  const submit = useSubmit(view)
  const left = useCountdown(view.remainingMs ?? 0, view)
  const root = useRef<HTMLDivElement>(null)
  const height = useScreenColumn(root, 520)
  const box = useRef<HTMLDivElement>(null)
  const side = useFitSquare(box)

  const [pad, dispatch] = useReducer(padReducer, null, () => loadDraft<Pad>(view.gameId, view.step) ?? EMPTY)
  const [tool, setTool] = useState<Tool>('pen')
  const [color, setColor] = useState(0)
  const [width, setWidth] = useState(1)
  const [big, setBig] = useState(false)

  useEffect(() => {
    saveDraft(view.gameId, view.step, pad)
  }, [pad, view.gameId, view.step])

  // Time is up (or the host ended the step): the pad stops taking strokes, and the one under the finger is sent too.
  const locked = view.remainingMs !== null && left === 0
  const pending = useRef<(() => Op | null) | null>(null)
  const blank = isBlank(pad.ops)
  useAutoSubmit(
    view,
    left,
    () => {
      const stroke = pending.current?.()
      const ops = stroke ? [...pad.ops, stroke] : pad.ops
      return isBlank(ops) ? null : { drawing: { ops } }
    },
    submit,
  )

  const prompt = task.prompt

  return (
    <div ref={root} className="flex flex-col gap-2" style={{ height }}>
      <StepTimer view={view} left={left} />
      {task.promptSkipped && <Note>Önceki adım boş kaldı</Note>}
      {prompt?.kind === 'drawing' && prompt.drawingId ? (
        <div className="flex items-center gap-3">
          <button type="button" aria-label="Çizimi büyüt" onClick={() => setBig(true)} className="press w-24 shrink-0 rounded-[10px]">
            <DrawingView id={prompt.drawingId} label="Yeniden çizilecek çizim" />
          </button>
          <p className="font-semibold">
            Bu çizimi kendi elinle yeniden çiz
            <span className="block text-sm font-normal text-ink-soft">Büyütmek için dokun.</span>
          </p>
          {big && (
            <Sheet title="Yeniden çizilecek çizim" onClose={() => setBig(false)}>
              <DrawingView id={prompt.drawingId} label="Yeniden çizilecek çizim" />
            </Sheet>
          )}
        </div>
      ) : (
        <h2 className="piece px-3 py-2 font-display text-lg leading-snug font-bold break-words">
          <span className="font-sans text-sm font-semibold text-ink-soft">Çiz: </span>
          {prompt?.text}
        </h2>
      )}

      <div ref={box} className="flex min-h-0 flex-1 items-center justify-center">
        <div style={{ width: side ?? '100%' }}>
          <DrawPad pad={pad} dispatch={dispatch} tool={tool} color={color} width={width} label="Çizim alanı" locked={locked} pendingRef={pending} />
        </div>
      </div>

      <Toolbar pad={pad} dispatch={dispatch} tool={tool} setTool={setTool} color={color} setColor={setColor} width={width} setWidth={setWidth}>
        <Button variant="primary" className="w-full" disabled={blank} onClick={() => void submit({ drawing: { ops: pad.ops } })}>
          Bitti
        </Button>
      </Toolbar>
    </div>
  )
}
