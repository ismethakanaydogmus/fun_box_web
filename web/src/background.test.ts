/// <reference types="node" />
import { readFileSync } from 'node:fs'
import { expect, it } from 'vitest'

// Android Chrome redraws an SVG background with live noise filters on every scroll and resize, which makes the
// whole site stutter there: the wood is drawn once ahead of time and shipped as a picture.
it('the wood behind every page is a ready-made picture, not a live SVG filter', () => {
  const css = readFileSync('src/index.css', 'utf8')
  const url = css.match(/background-image:\s*url\('([^']+)'\)/)?.[1]
  expect(url).toMatch(/\.webp$/)
})
