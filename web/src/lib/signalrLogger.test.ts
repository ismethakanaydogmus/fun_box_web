import { LogLevel } from '@microsoft/signalr'
import { afterEach, expect, it, vi } from 'vitest'
import { quietLogger } from './signalrLogger'

afterEach(() => vi.restoreAllMocks())

it('drops the errors of a connection we stopped ourselves', () => {
  const error = vi.spyOn(console, 'error').mockImplementation(() => {})
  const log = quietLogger(() => true)
  log.log(LogLevel.Error, 'Failed to start the connection: Error: The connection was stopped during negotiation.')
  log.log(LogLevel.Error, 'Failed to start the HttpConnection before stop() was called.')
  expect(error).not.toHaveBeenCalled()
})

it('keeps real errors and warnings, drops chatter', () => {
  const error = vi.spyOn(console, 'error').mockImplementation(() => {})
  const warn = vi.spyOn(console, 'warn').mockImplementation(() => {})
  const info = vi.spyOn(console, 'info').mockImplementation(() => {})
  const log = quietLogger(() => false)
  log.log(LogLevel.Error, 'The connection was stopped during negotiation.')
  log.log(LogLevel.Warning, 'slow')
  log.log(LogLevel.Information, 'connected')
  expect(error).toHaveBeenCalledTimes(1)
  expect(warn).toHaveBeenCalledTimes(1)
  expect(info).not.toHaveBeenCalled()
})
