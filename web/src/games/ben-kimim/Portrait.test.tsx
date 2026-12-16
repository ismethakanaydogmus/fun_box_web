import { render, screen } from '@testing-library/react'
import { expect, it } from 'vitest'
import { Portrait } from './Portrait'

it('shows the person with their name', () => {
  render(<Portrait id="b01" size={80} />)
  expect(screen.getByText('Zeynep')).toBeInTheDocument()
  expect(document.querySelector('img')).toHaveAttribute('src')
})

it('hidden: a question mark labelled as me, no name', () => {
  render(<Portrait id={null} hidden size={80} />)
  expect(screen.getByLabelText('Sen')).toHaveTextContent('?')
  expect(document.querySelector('img')).toBeNull()
})

it('down: marked, still named', () => {
  const { container } = render(<Portrait id="b02" down size={80} />)
  expect(container.firstElementChild).toHaveAttribute('data-down', 'true')
  expect(screen.getByText('Mehmet')).toBeInTheDocument()
})

it('label replaces the caption', () => {
  render(<Portrait id="b02" size={80} label="ali" />)
  expect(screen.getByText('ali')).toBeInTheDocument()
})
