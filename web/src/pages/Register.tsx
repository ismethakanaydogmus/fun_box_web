import { useEffect, useState, type FormEvent } from 'react'
import { Link, useNavigate } from 'react-router'
import { apiFetch } from '../lib/api'
import { useAuth } from '../lib/auth'
import { Button } from '../ui/Button'
import { Field } from '../ui/Field'
import { AuthLayout } from './AuthLayout'

const USERNAME = /^[a-zA-ZçğıöşüÇĞİÖŞÜ0-9_]{3,20}$/
const RULE = '3–20 karakter; harf, rakam ve _ kullanabilirsin.'

type Availability = 'unknown' | 'checking' | 'available' | 'taken'

export default function Register() {
  const { register } = useAuth()
  const navigate = useNavigate()
  const [username, setUsername] = useState('')
  const [password, setPassword] = useState('')
  const [confirm, setConfirm] = useState('')
  const [availability, setAvailability] = useState<Availability>('unknown')
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  const name = username.trim()
  const nameValid = USERNAME.test(name)

  useEffect(() => {
    if (!nameValid) {
      setAvailability('unknown')
      return
    }
    setAvailability('checking')
    let cancelled = false
    const timer = setTimeout(async () => {
      try {
        const r = await apiFetch<{ available: boolean }>(`/api/auth/username-available?u=${encodeURIComponent(name)}`)
        if (!cancelled) setAvailability(r.available ? 'available' : 'taken')
      } catch {
        if (!cancelled) setAvailability('unknown')
      }
    }, 400)
    return () => {
      cancelled = true
      clearTimeout(timer)
    }
  }, [name, nameValid])

  const nameError =
    name && !nameValid ? RULE : availability === 'taken' ? 'Bu kullanıcı adı alınmış' : null
  const nameHint = availability === 'available' ? 'Bu ad senin olabilir.' : RULE

  async function submit(e: FormEvent) {
    e.preventDefault()
    setError(null)
    if (password.length < 6) return setError('Şifre en az 6 karakter olmalı.')
    if (password !== confirm) return setError('Şifreler eşleşmiyor')
    setBusy(true)
    try {
      await register(name, password)
      navigate('/', { replace: true })
    } catch (err) {
      setError((err as Error).message)
    } finally {
      setBusy(false)
    }
  }

  return (
    <AuthLayout
      title="Kayıt ol"
      footer={
        <p>
          Zaten hesabın var mı?{' '}
          <Link to="/giris" className="font-semibold text-felt underline underline-offset-4">
            Giriş yap
          </Link>
        </p>
      }
    >
      <form onSubmit={submit} className="flex flex-col gap-4" noValidate>
        <Field
          label="Kullanıcı adı"
          autoComplete="username"
          autoCapitalize="none"
          maxLength={20}
          value={username}
          onChange={(e) => setUsername(e.target.value)}
          hint={nameHint}
          error={nameError}
        />
        <Field label="Şifre" type="password" autoComplete="new-password" value={password} onChange={(e) => setPassword(e.target.value)} hint="En az 6 karakter." />
        <Field label="Şifre tekrar" type="password" autoComplete="new-password" value={confirm} onChange={(e) => setConfirm(e.target.value)} />
        {error && (
          <p role="alert" className="font-semibold text-brick">
            {error}
          </p>
        )}
        <Button type="submit" variant="primary" disabled={busy || !nameValid || availability === 'taken'}>
          Kayıt ol
        </Button>
        <p className="text-xs text-ink-soft">Şifreni unutursan sıfırlama yolu yok, bir yere not et.</p>
      </form>
    </AuthLayout>
  )
}
