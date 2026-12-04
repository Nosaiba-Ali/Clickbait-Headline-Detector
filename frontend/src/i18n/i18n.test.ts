import { en } from './en'

describe('i18n', () => {
  it('English dictionary has keys', () => {
    expect(Object.keys(en).length).toBeGreaterThan(10)
  })
  it('no empty translations', () => {
    for (const [k, v] of Object.entries(en)) expect(v.trim(), k).not.toBe('')
  })
})
