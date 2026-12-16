import { render, screen } from '@testing-library/react'
import { expect, it } from 'vitest'
import { me, myTurnView, playingView } from './fixtures'
import { TurnBar } from './TurnBar'

it("names whose turn it is, with the hand count", () => {
  render(<TurnBar view={playingView()} meId={me.id} />)
  expect(screen.getByText('Sıra: ayse')).toBeInTheDocument()
  expect(screen.getByText('El 1/5')).toBeInTheDocument()
  expect(screen.getByRole('timer')).toHaveTextContent('2:00')
})

it('tells me when it is mine', () => {
  render(<TurnBar view={myTurnView()} meId={me.id} />)
  expect(screen.getByText('Sıra sende!')).toBeInTheDocument()
  expect(screen.queryByText(/^Sıra:/)).not.toBeInTheDocument()
})

it('turns red in the last twenty seconds', () => {
  const { rerender } = render(<TurnBar view={playingView({ remainingMs: 25_000 })} meId={me.id} />)
  expect(screen.getByRole('timer')).not.toHaveClass('text-brick')
  rerender(<TurnBar view={playingView({ remainingMs: 15_000 })} meId={me.id} />)
  expect(screen.getByRole('timer')).toHaveClass('text-brick')
})
