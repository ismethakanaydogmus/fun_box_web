import { beforeEach, expect, it } from 'vitest'
import { loadDraft, saveDraft } from './draft'

beforeEach(() => sessionStorage.clear())

it('keeps only the current step of the current game, so storage never fills up', () => {
  sessionStorage.setItem('baska', 'x')
  saveDraft('old', 3, 'eski oyun')
  saveDraft('g1', 0, 'ilk adım')
  saveDraft('g1', 1, { ops: [] })
  expect(loadDraft('g1', 1)).toEqual({ ops: [] })
  expect(loadDraft('g1', 0)).toBeNull()
  expect(loadDraft('old', 3)).toBeNull()
  expect(sessionStorage.getItem('baska')).toBe('x')
})
