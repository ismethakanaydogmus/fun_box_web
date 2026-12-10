import { render, screen } from '@testing-library/react'
import { expect, it } from 'vitest'
import { ayse, handOverView, me, tableView } from './fixtures'
import { Shout } from './Shout'
import type { Move, SonKartView } from './types'

const move = (kind: Move['kind'], user: string, seq: number, count = 0): Move => ({ seq, user, kind, card: null, count })

function shoutAfter(first: SonKartView, next: SonKartView) {
  const r = render(<Shout view={first} />)
  r.rerender(<Shout view={next} />)
}

it('a last-card call', () => {
  shoutAfter(tableView(), tableView({ lastMove: move('call', ayse.id, 1) }))
  expect(screen.getByRole('status')).toHaveTextContent('ayse: Son kart!')
})

it('a catch', () => {
  shoutAfter(tableView(), tableView({ lastMove: move('catch', me.id, 2, 2) }))
  expect(screen.getByRole('status')).toHaveTextContent('ali yakalandı! +2')
})

it('a hand going out', () => {
  shoutAfter(tableView(), handOverView())
  expect(screen.getByRole('status')).toHaveTextContent('ayse elini bitirdi!')
})

it('nothing for plays and draws', () => {
  shoutAfter(tableView(), tableView({ lastMove: move('draw', ayse.id, 3, 1) }))
  expect(screen.getByRole('status')).toHaveTextContent('')
})

it('nothing when the screen opens on the move', () => {
  render(<Shout view={tableView({ lastMove: move('call', ayse.id, 4) })} />)
  expect(screen.getByRole('status')).toHaveTextContent('')
  render(<Shout view={handOverView()} />)
  for (const s of screen.getAllByRole('status')) expect(s).toHaveTextContent('')
})
