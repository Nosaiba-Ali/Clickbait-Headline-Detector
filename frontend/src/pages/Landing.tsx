import { ArrowRight, BrainCircuit, Eraser, FileSpreadsheet, Globe2, History, Lightbulb, Gauge, ScanSearch, Sparkles, Boxes, ShieldCheck } from 'lucide-react'
import { Link } from 'react-router-dom'
import { Logo, ThemeToggle } from '../components/ui'
import { useI18n } from '../context/I18nContext'
import { useAsync } from '../hooks/useAsync'
import { pct } from '../lib'
import { api } from '../services/api'
import { TECH } from './About'
import type { Key } from '../i18n/en'

const HOW = [{ i: ScanSearch, n: 1 }, { i: Eraser, n: 2 }, { i: Boxes, n: 3 }, { i: BrainCircuit, n: 4 }] as const
const FEAT = [{ i: Gauge, n: 1 }, { i: Lightbulb, n: 2 }, { i: FileSpreadsheet, n: 3 }, { i: History, n: 4 }, { i: ShieldCheck, n: 5 }, { i: Globe2, n: 6 }] as const

export default function Landing() {
  const { t } = useI18n()
  const info = useAsync(api.modelInfo, [])
  const rep = info.data?.notebook_reported
  const svm = rep?.comparison.find((m) => m.model === rep.selected_model)
  return (
    <div className="bg-canvas dark:bg-slate-950">
      <header className="absolute inset-x-0 top-0 z-20">
        <div className="mx-auto flex max-w-6xl items-center justify-between px-4 py-5 sm:px-6">
          <Logo dark />
          <nav className="hidden items-center gap-6 text-sm font-medium text-slate-300 md:flex">
            <a href="#how" className="hover:text-white">{t('landing.how.title')}</a><a href="#features" className="hover:text-white">{t('landing.feat.title')}</a><a href="#performance" className="hover:text-white">{t('landing.perf.title')}</a><Link to="/about" className="hover:text-white">{t('nav.about')}</Link>
          </nav>
          <div className="flex items-center gap-3"><ThemeToggle darkBg /><Link to="/dashboard" className="btn-primary hidden !py-2 sm:inline-flex">{t('nav.launch')}</Link></div>
        </div>
      </header>

      <section className="relative overflow-hidden bg-navy pb-24 pt-32 text-white">
        <div className="pointer-events-none absolute -top-32 start-1/2 h-96 w-96 -translate-x-1/2 rounded-full bg-electric/30 blur-3xl" />
        <div className="pointer-events-none absolute -bottom-24 end-0 h-80 w-80 rounded-full bg-violet/30 blur-3xl" />
        <div className="relative mx-auto max-w-4xl px-4 text-center sm:px-6">
          <span className="inline-flex items-center gap-2 rounded-full border border-white/15 bg-white/5 px-3.5 py-1 text-xs font-medium text-cyan"><Sparkles size={14} />{t('landing.badge')}</span>
          <h1 className="mt-6 text-4xl font-extrabold leading-tight tracking-tight sm:text-6xl">{t('landing.title')}</h1>
          <p className="mx-auto mt-5 max-w-2xl text-lg text-slate-300">{t('landing.subtitle')}</p>
          <div className="mt-8 flex flex-wrap justify-center gap-3">
            <Link to="/analyze" className="btn-primary !px-6 !py-3 text-base">{t('landing.start')}<ArrowRight size={18} /></Link>
            <a href="#how" className="btn !px-6 !py-3 text-base border border-white/25 text-white hover:bg-white/10">{t('landing.learn')}</a>
          </div>
        </div>
      </section>

      <section id="how" className="mx-auto max-w-6xl px-4 py-20 sm:px-6">
        <div className="mx-auto max-w-2xl text-center"><h2 className="text-3xl font-bold text-navy dark:text-white">{t('landing.how.title')}</h2><p className="mt-2 text-slate-600 dark:text-slate-400">{t('landing.how.sub')}</p></div>
        <div className="mt-10 grid gap-5 sm:grid-cols-2 lg:grid-cols-4">
          {HOW.map(({ i: I, n }) => (
            <div key={n} className="card p-6 text-center">
              <div className="mx-auto grid h-12 w-12 place-items-center rounded-xl bg-gradient-to-br from-electric/10 to-violet/10 text-electric"><I size={24} /></div>
              <div className="mt-4 text-xs font-bold uppercase tracking-widest text-cyan">0{n}</div>
              <h3 className="mt-1 font-semibold text-navy dark:text-white">{t(`landing.step.${n}.t` as Key)}</h3>
              <p className="mt-2 text-sm text-slate-600 dark:text-slate-400">{t(`landing.step.${n}.d` as Key)}</p>
            </div>
          ))}
        </div>
      </section>

      <section id="features" className="bg-white py-20 dark:bg-slate-900">
        <div className="mx-auto max-w-6xl px-4 sm:px-6">
          <div className="mx-auto max-w-2xl text-center"><h2 className="text-3xl font-bold text-navy dark:text-white">{t('landing.feat.title')}</h2><p className="mt-2 text-slate-600 dark:text-slate-400">{t('landing.feat.sub')}</p></div>
          <div className="mt-10 grid gap-5 sm:grid-cols-2 lg:grid-cols-3">
            {FEAT.map(({ i: I, n }) => (
              <div key={n} className="card p-6">
                <span className="grid h-10 w-10 place-items-center rounded-xl bg-slate-100 text-electric dark:bg-slate-800"><I size={20} /></span>
                <h3 className="mt-4 font-semibold text-navy dark:text-white">{t(`landing.feat.${n}.t` as Key)}</h3>
                <p className="mt-1 text-sm text-slate-600 dark:text-slate-400">{t(`landing.feat.${n}.d` as Key)}</p>
              </div>
            ))}
          </div>
        </div>
      </section>

      <section id="performance" className="mx-auto max-w-6xl px-4 py-20 sm:px-6">
        <div className="mx-auto max-w-2xl text-center"><h2 className="text-3xl font-bold text-navy dark:text-white">{t('landing.perf.title')}</h2><p className="mt-2 text-slate-600 dark:text-slate-400">{t('landing.perf.sub')}</p></div>
        <div className="mt-10 grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
          {([['common.accuracy', svm?.accuracy], ['common.precision', svm?.precision], ['common.recall', svm?.recall], ['common.f1', svm?.f1]] as const).map(([k, v]) => (
            <div key={k} className="card p-6 text-center"><div className="text-3xl font-extrabold text-electric">{v != null ? pct(v) : '—'}</div><div className="mt-1 text-sm font-medium text-slate-600 dark:text-slate-400">{t(k)}</div><div className="mt-1 text-[11px] text-slate-400">{t('common.reported')}</div></div>
          ))}
        </div>
        <p className="mx-auto mt-6 max-w-3xl text-center text-xs text-slate-500 dark:text-slate-400">{t('landing.perf.note')}</p>
      </section>

      <section className="bg-navy py-16 text-white">
        <div className="mx-auto max-w-4xl px-4 text-center sm:px-6">
          <h2 className="text-3xl font-bold">{t('landing.tech.title')}</h2>
          <p className="mt-2 text-slate-300">{t('landing.tech.sub')}</p>
          <div className="mt-6 flex flex-wrap justify-center gap-2">{TECH.map((x) => <span key={x} className="rounded-full border border-white/15 bg-white/5 px-4 py-1.5 text-sm text-slate-200">{x}</span>)}</div>
        </div>
      </section>

      <footer className="border-t border-slate-200 bg-white dark:border-slate-800 dark:bg-slate-900">
        <div className="mx-auto flex max-w-6xl flex-col items-center justify-between gap-4 px-4 py-8 text-sm text-slate-500 dark:text-slate-400 sm:flex-row sm:px-6">
          <Logo />
          <p>{t('landing.footer.disclaimer')}</p>
          <p>{t('landing.footer.built')}</p>
        </div>
      </footer>
    </div>
  )
}
