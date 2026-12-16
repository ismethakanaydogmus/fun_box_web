import { LogLevel, type ILogger } from '@microsoft/signalr'

/** SignalR's stop-while-connecting complaints, which a reload or a token refresh causes on purpose. */
const STOPPED = /stopped during negotiation|before stop\(\) was called/

/**
 * Warnings and errors to the console, except the ones a connection we are stopping ourselves raises
 * (`stopping()` says whether we are).
 */
export function quietLogger(stopping: () => boolean): ILogger {
  return {
    log(level: LogLevel, message: string) {
      if (level < LogLevel.Warning || level === LogLevel.None) return
      if (stopping() && STOPPED.test(message)) return
      if (level === LogLevel.Warning) console.warn(message)
      else console.error(message)
    },
  }
}
