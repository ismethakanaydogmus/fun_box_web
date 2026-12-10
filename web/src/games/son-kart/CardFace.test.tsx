import { render, screen } from '@testing-library/react'
import { expect, it } from 'vitest'
import { CardFace } from './CardFace'
import { card } from './fixtures'

it.each([
  [card('kiremit', 'sayi', 5), 'Kiremit 5'],
  [card('hardal', 'atla'), 'Hardal Atla'],
  [card('cuha', 'don'), 'Çuha Dön'],
  [card('murdum', 'arti2'), 'Mürdüm +2'],
  [card(null, 'renk'), 'Renk'],
  [card(null, 'arti4'), '+4 Renk'],
])('names the card', (c, name) => {
  render(<CardFace card={c} />)
  expect(screen.getByRole('img', { name })).toBeInTheDocument()
})

it('a face-down card only says it is face down', () => {
  render(<CardFace card={card('kiremit', 'sayi', 5)} faceDown />)
  expect(screen.getByRole('img', { name: 'Kapalı kart' })).toBeInTheDocument()
  expect(screen.queryByText('5')).not.toBeInTheDocument()
})

it('each color carries its own corner pattern', () => {
  const { container } = render(
    <>
      {(['kiremit', 'hardal', 'cuha', 'murdum'] as const).map((c) => (
        <CardFace key={c} card={card(c, 'sayi', 2)} />
      ))}
    </>,
  )
  const patterns = [...container.querySelectorAll('[data-pattern]')].map((e) => e.getAttribute('data-pattern'))
  expect(new Set(patterns)).toEqual(new Set(['cizgi', 'nokta', 'dalga', 'kare']))
})
