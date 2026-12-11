import { useState, type Dispatch, type ReactNode } from 'react'
import { Button } from '../../ui/Button'
import { Sheet } from '../../ui/Sheet'
import { PALETTE, WIDTHS, isBlank, type Pad, type PadAction } from './drawing'

export type Tool = 'pen' | 'eraser' | 'fill'

const WIDTH_NAMES = ['İnce', 'Orta', 'Kalın', 'Çok kalın']

function ToolButton({ label, pressed, onClick, disabled, children }: { label: string; pressed?: boolean; onClick: () => void; disabled?: boolean; children: ReactNode }) {
  return (
    <button
      type="button"
      aria-label={label}
      aria-pressed={pressed}
      disabled={disabled}
      onClick={onClick}
      className={`press grid aspect-square max-w-11 min-w-0 flex-1 place-items-center rounded-[10px] border-2 border-ink disabled:opacity-35 ${pressed ? 'bg-ink text-card' : 'bg-card text-ink'}`}
    >
      {children}
    </button>
  )
}

const Icon = ({ d }: { d: string }) => (
  <svg viewBox="0 0 24 24" width="22" height="22" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
    <path d={d} />
  </svg>
)

const ICONS = {
  pen: 'M4 20l1-5L16 4l4 4L9 19zM14 6l4 4',
  eraser: 'M8 20h12M4 15l9-9 6 6-7 7H8z',
  fill: 'M5 11l7-7 7 7-7 7zM5 11h14M20 16c0 1.5-1 3-2 3s-2-1.5-2-3 2-4 2-4 2 2.5 2 4z',
  undo: 'M9 14L4 9l5-5M4 9h10a6 6 0 010 12h-3',
  redo: 'M15 14l5-5-5-5M20 9H10a6 6 0 000 12h3',
  clear: 'M4 7h16M9 7V4h6v3M6 7l1 13h10l1-13',
}

/** Pen, eraser and fill; colour and width; undo, redo and clear. Sits under the canvas, within a thumb's reach. */
export function Toolbar({
  pad,
  dispatch,
  tool,
  setTool,
  color,
  setColor,
  width,
  setWidth,
  children,
}: {
  pad: Pad
  dispatch: Dispatch<PadAction>
  tool: Tool
  setTool: (t: Tool) => void
  color: number
  setColor: (c: number) => void
  width: number
  setWidth: (w: number) => void
  /** Goes at the end of the undo row (the "Bitti" button). */
  children?: ReactNode
}) {
  const [palette, setPalette] = useState(false)
  const [confirm, setConfirm] = useState(false)

  return (
    <div className="flex flex-col gap-2">
      {palette && (
        <div role="group" aria-label="Renkler" className="piece grid grid-cols-9 gap-1.5 p-2">
          {PALETTE.map((hex, i) => (
            <button
              key={hex}
              type="button"
              aria-label={`Renk ${i + 1}`}
              aria-pressed={color === i}
              onClick={() => {
                setColor(i)
                if (tool === 'eraser') setTool('pen')
                setPalette(false)
              }}
              style={{ background: hex }}
              className={`aspect-square w-full rounded-full border-2 border-ink ${color === i ? 'ring-[3px] ring-ink ring-offset-2 ring-offset-card' : ''}`}
            />
          ))}
        </div>
      )}
      <div className="flex items-center gap-1.5">
        <ToolButton label="Kalem" pressed={tool === 'pen'} onClick={() => setTool('pen')}>
          <Icon d={ICONS.pen} />
        </ToolButton>
        <ToolButton label="Silgi" pressed={tool === 'eraser'} onClick={() => setTool('eraser')}>
          <Icon d={ICONS.eraser} />
        </ToolButton>
        <ToolButton label="Kova" pressed={tool === 'fill'} onClick={() => setTool('fill')}>
          <Icon d={ICONS.fill} />
        </ToolButton>
        <button
          type="button"
          aria-label="Renk"
          aria-expanded={palette}
          onClick={() => setPalette((o) => !o)}
          className="press grid aspect-square max-w-11 min-w-0 flex-1 place-items-center rounded-[10px] border-2 border-ink bg-card"
        >
          <span className="h-3/5 w-3/5 rounded-full border-2 border-ink" style={{ background: PALETTE[color] }} />
        </button>
        <div className="flex min-w-0 flex-4 items-center justify-end gap-1.5" role="group" aria-label="Kalınlık">
          {WIDTHS.map((w, i) => (
            <ToolButton key={w} label={WIDTH_NAMES[i]} pressed={width === i} onClick={() => setWidth(i)}>
              <span className="rounded-full bg-current" style={{ width: 3 + i * 5, height: 3 + i * 5 }} />
            </ToolButton>
          ))}
        </div>
      </div>
      <div className="flex items-center gap-1.5">
        <ToolButton label="Geri al" onClick={() => dispatch({ type: 'undo' })} disabled={!pad.ops.length}>
          <Icon d={ICONS.undo} />
        </ToolButton>
        <ToolButton label="Yinele" onClick={() => dispatch({ type: 'redo' })} disabled={!pad.undone.length}>
          <Icon d={ICONS.redo} />
        </ToolButton>
        <ToolButton label="Temizle" onClick={() => setConfirm(true)} disabled={isBlank(pad.ops)}>
          <Icon d={ICONS.clear} />
        </ToolButton>
        <div className="ml-1.5 flex flex-3">{children}</div>
      </div>
      {confirm && (
        <Sheet title="Çizim silinsin mi?" onClose={() => setConfirm(false)}>
          <p className="text-ink-soft">Geri al ile yine getirebilirsin.</p>
          <div className="grid grid-cols-2 gap-3">
            <Button onClick={() => setConfirm(false)}>Vazgeç</Button>
            <Button
              variant="danger"
              onClick={() => {
                dispatch({ type: 'clear' })
                setConfirm(false)
              }}
            >
              Sil
            </Button>
          </div>
        </Sheet>
      )}
    </div>
  )
}
