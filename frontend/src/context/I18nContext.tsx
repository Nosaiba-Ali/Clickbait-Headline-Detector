import { createContext, useCallback, useContext, useEffect, useMemo, type ReactNode } from 'react'
import { en, type Key } from '../i18n/en'

export type Lang = 'en'
interface Ctx { lang: Lang; dir: 'ltr'; setLang: (l: Lang) => void; t: (k: Key) => string; locale: string }
const I18n = createContext<Ctx | null>(null)

export function I18nProvider({ children }: { children: ReactNode }) {
  useEffect(() => { document.documentElement.lang = 'en'; document.documentElement.dir = 'ltr' }, [])
  const setLang = useCallback((_l: Lang) => {}, [])
  const t = useCallback((k: Key) => en[k], [])
  const value = useMemo(() => ({ lang: 'en' as const, dir: 'ltr' as const, setLang, t, locale: 'en-US' }), [setLang, t])
  return <I18n.Provider value={value}>{children}</I18n.Provider>
}

export function useI18n() {
  const c = useContext(I18n)
  if (!c) throw new Error('useI18n must be used within I18nProvider')
  return c
}
