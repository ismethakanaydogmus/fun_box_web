import type { ReactNode } from 'react'
import { Logo } from '../ui/Logo'

export function AuthLayout({ title, children, footer }: { title: string; children: ReactNode; footer: ReactNode }) {
  return (
    <main className="mx-auto flex min-h-dvh max-w-md flex-col justify-center gap-8 px-5 py-10">
      <header className="flex flex-col gap-3">
        <Logo />
        <p className="text-lg text-ink-soft">Arkadaşlarla Tabu ve Tombala, herkes kendi telefonundan.</p>
      </header>
      <section className="piece deal-in flex flex-col gap-5 p-6">
        <h1 className="text-2xl font-bold">{title}</h1>
        {children}
      </section>
      <footer className="text-center">{footer}</footer>
    </main>
  )
}
