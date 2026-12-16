import { render, screen } from '@testing-library/react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { ayse, me, suspenseView } from './fixtures'
import * as sound from './sound'
import { Suspense } from './Suspense'

vi.mock('./sound', () => ({ prime: vi.fn(), tension: vi.fn(), win: vi.fn(), lose: vi.fn() }))

const animate = vi.fn()
const vibrate = vi.fn()
function reducedMotion(on: boolean) {
  vi.stubGlobal('matchMedia', (q: string) => ({ matches: on && q.includes('reduce'), media: q, addEventListener() {}, removeEventListener() {} }))
}
beforeEach(() => {
  animate.mockClear()
  vibrate.mockClear()
  vi.mocked(sound.tension).mockClear()
  Element.prototype.animate = animate as never
  Object.defineProperty(navigator, 'vibrate', { value: vibrate, configurable: true })
  reducedMotion(false)
})
afterEach(() => {
  vi.unstubAllGlobals()
  delete (Element.prototype as { animate?: unknown }).animate
  delete (navigator as { vibrate?: unknown }).vibrate
})

it("someone else's guess: everyone sees it and feels it, only the guesser hears it", () => {
  render(<Suspense view={suspenseView()} meId={me.id} />)
  expect(screen.getByText('ayse tahmin ediyor: Mustafa…')).toBeInTheDocument()
  expect(vibrate).toHaveBeenCalledWith([80, 120, 80, 120, 80, 120, 80])
  expect(sound.tension).not.toHaveBeenCalled()
  const frames = animate.mock.calls[0][0] as Keyframe[]
  expect(frames.some((f) => String(f.transform).includes('translate'))).toBe(true)
})

it('my own guess plays the tension', () => {
  render(<Suspense view={suspenseView()} meId={ayse.id} />)
  expect(sound.tension).toHaveBeenCalledWith(3000)
})

it('reduced motion: a pulse, no shaking', () => {
  reducedMotion(true)
  render(<Suspense view={suspenseView()} meId={me.id} />)
  const frames = animate.mock.calls[0][0] as Keyframe[]
  expect(frames.every((f) => !String(f.transform).includes('translate'))).toBe(true)
  expect(frames.some((f) => String(f.transform).includes('scale'))).toBe(true)
})

it('nothing without a guess', () => {
  const { container } = render(<Suspense view={suspenseView({ guess: null })} meId={me.id} />)
  expect(container).toBeEmptyDOMElement()
  expect(vibrate).not.toHaveBeenCalled()
})

it('the words sit on the card with the face', () => {
  render(<Suspense view={suspenseView()} meId={me.id} />)
  const card = screen.getByText('Mustafa', { selector: 'span' }).closest('[data-card]')
  expect(card).toContainElement(screen.getByText('ayse tahmin ediyor: Mustafa…'))
})

it('keeps shaking until the result comes', () => {
  render(<Suspense view={suspenseView()} meId={me.id} />)
  expect((animate.mock.calls[0][1] as KeyframeAnimationOptions).iterations).toBe(Infinity)
})
