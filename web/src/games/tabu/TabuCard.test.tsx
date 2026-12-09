import { render, screen } from '@testing-library/react'
import { expect, it } from 'vitest'
import { TabuCard } from './TabuCard'

const card = (word: string) => ({ word, forbidden: ['a', 'b', 'c', 'd', 'e'] })

it('shrinks long words so a word never breaks in the middle', () => {
  const { rerender } = render(<TabuCard card={card('Çay')} />)
  expect(screen.getByRole('heading')).toHaveClass('text-4xl')

  rerender(<TabuCard card={card('Ağzı kulaklarında')} />)
  expect(screen.getByRole('heading')).toHaveClass('text-3xl')

  rerender(<TabuCard card={card('Dayanıklılıkçılardan')} />)
  expect(screen.getByRole('heading')).toHaveClass('text-2xl')
})
