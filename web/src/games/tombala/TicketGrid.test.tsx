import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { expect, it, vi } from 'vitest'
import { ticket } from './fixtures'
import { TicketGrid } from './TicketGrid'

it('draws a 3 by 9 card with 15 numbers', () => {
  render(<TicketGrid ticket={ticket} />)
  const grid = screen.getByRole('grid', { name: 'Tombala kartı' })
  expect(within(grid).getAllByRole('row')).toHaveLength(3)
  expect(within(grid).getAllByRole('gridcell')).toHaveLength(27)
  expect(within(grid).getAllByText(/^\d+$/)).toHaveLength(15)
})

it('lets you mark only drawn numbers', async () => {
  const onToggle = vi.fn()
  render(<TicketGrid ticket={ticket} drawn={[3, 21]} marked={[21]} onToggle={onToggle} />)

  expect(screen.getByRole('button', { name: '14' })).toBeDisabled()
  expect(screen.getByRole('button', { name: '21' })).toHaveAttribute('aria-pressed', 'true')
  await userEvent.click(screen.getByRole('button', { name: '3' }))

  expect(onToggle).toHaveBeenCalledWith(3)
})
