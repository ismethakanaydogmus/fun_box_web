import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { useReducer, useState } from 'react'
import { expect, it } from 'vitest'
import { isBlank, padReducer, type Pad } from './drawing'
import { Toolbar, type Tool } from './Toolbar'

function Harness({ start = { ops: [], undone: [] } }: { start?: Pad }) {
  const [pad, dispatch] = useReducer(padReducer, start)
  const [tool, setTool] = useState<Tool>('pen')
  const [color, setColor] = useState(0)
  const [width, setWidth] = useState(1)
  return (
    <>
      <Toolbar pad={pad} dispatch={dispatch} tool={tool} setTool={setTool} color={color} setColor={setColor} width={width} setWidth={setWidth}>
        <button type="button">Bitti</button>
      </Toolbar>
      <output>{`${pad.ops.length} ${isBlank(pad.ops) ? 'boş' : 'dolu'} ${color}`}</output>
    </>
  )
}

const drawn: Pad = { ops: [{ t: 's', c: 0, w: 1, p: [1, 1, 5, 5] }], undone: [] }

it('picks a tool and a width', async () => {
  render(<Harness />)
  expect(screen.getByRole('button', { name: 'Kalem' })).toHaveAttribute('aria-pressed', 'true')
  await userEvent.click(screen.getByRole('button', { name: 'Kova' }))
  expect(screen.getByRole('button', { name: 'Kova' })).toHaveAttribute('aria-pressed', 'true')
  expect(screen.getByRole('button', { name: 'Kalem' })).toHaveAttribute('aria-pressed', 'false')
  await userEvent.click(screen.getByRole('button', { name: 'Kalın' }))
  expect(screen.getByRole('button', { name: 'Kalın' })).toHaveAttribute('aria-pressed', 'true')
  expect(screen.getByRole('button', { name: 'Orta' })).toHaveAttribute('aria-pressed', 'false')
})

it('opens the palette and picks a colour; picking a colour leaves the eraser', async () => {
  render(<Harness />)
  await userEvent.click(screen.getByRole('button', { name: 'Silgi' }))
  await userEvent.click(screen.getByRole('button', { name: 'Renk' }))
  expect(screen.getAllByRole('button', { name: /^Renk \d+$/ })).toHaveLength(18)
  await userEvent.click(screen.getByRole('button', { name: 'Renk 5' }))
  expect(screen.queryByRole('button', { name: 'Renk 5' })).not.toBeInTheDocument()
  expect(screen.getByRole('status')).toHaveTextContent('0 boş 4')
  expect(screen.getByRole('button', { name: 'Kalem' })).toHaveAttribute('aria-pressed', 'true')
})

it('undo and redo are off with nothing to do', async () => {
  render(<Harness />)
  expect(screen.getByRole('button', { name: 'Geri al' })).toBeDisabled()
  expect(screen.getByRole('button', { name: 'Yinele' })).toBeDisabled()
  expect(screen.getByRole('button', { name: 'Temizle' })).toBeDisabled()
})

it('clearing asks first', async () => {
  render(<Harness start={drawn} />)
  await userEvent.click(screen.getByRole('button', { name: 'Temizle' }))
  expect(screen.getByRole('dialog', { name: 'Çizim silinsin mi?' })).toBeInTheDocument()
  await userEvent.click(screen.getByRole('button', { name: 'Vazgeç' }))
  expect(screen.getByRole('status')).toHaveTextContent('1 dolu')
  await userEvent.click(screen.getByRole('button', { name: 'Temizle' }))
  await userEvent.click(screen.getByRole('button', { name: 'Sil' }))
  expect(screen.getByRole('status')).toHaveTextContent('2 boş')
  await userEvent.click(screen.getByRole('button', { name: 'Geri al' }))
  expect(screen.getByRole('status')).toHaveTextContent('1 dolu')
  await userEvent.click(screen.getByRole('button', { name: 'Yinele' }))
  expect(screen.getByRole('status')).toHaveTextContent('2 boş')
})

it('keeps the done button on the undo row', () => {
  render(<Harness />)
  const row = screen.getByRole('button', { name: 'Geri al' }).parentElement!
  expect(row).toContainElement(screen.getByRole('button', { name: 'Bitti' }))
})
