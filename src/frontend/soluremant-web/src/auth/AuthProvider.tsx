import Keycloak from 'keycloak-js'
import { createContext, useContext, useEffect, useMemo, useState, type ReactNode } from 'react'
import { configureTokenProvider } from '../api/client'

type AuthState = {
  authenticated: boolean
  loading: boolean
  roles: string[]
  login: () => void
  logout: () => void
  token: () => Promise<string | undefined>
}

const AuthContext = createContext<AuthState | undefined>(undefined)
const devMode = import.meta.env.VITE_AUTH_MODE === 'development'

export function AuthProvider({ children }: { children: ReactNode }) {
  const [keycloak, setKeycloak] = useState<Keycloak | null>(null)
  const [loading, setLoading] = useState(!devMode)
  const [authenticated, setAuthenticated] = useState(devMode)
  const [roles, setRoles] = useState<string[]>(devMode ? ['Administrator', 'Manager', 'Viewer'] : [])

  useEffect(() => {
    if (devMode) return
    const kc = new Keycloak({
      url: import.meta.env.VITE_KEYCLOAK_URL ?? 'http://localhost:8080',
      realm: import.meta.env.VITE_KEYCLOAK_REALM ?? 'soluremant',
      clientId: import.meta.env.VITE_KEYCLOAK_CLIENT_ID ?? 'soluremant-web',
    })
    kc.init({ onLoad: 'login-required', pkceMethod: 'S256', checkLoginIframe: false })
      .then((ok) => {
        setKeycloak(kc)
        setAuthenticated(ok)
        setRoles(kc.realmAccess?.roles ?? [])
      })
      .finally(() => setLoading(false))
  }, [])

  const value = useMemo<AuthState>(() => ({
    authenticated,
    loading,
    roles,
    login: () => { if (devMode) setAuthenticated(true); else void keycloak?.login() },
    logout: () => { if (devMode) setAuthenticated(false); else void keycloak?.logout({ redirectUri: window.location.origin }) },
    token: async () => {
      if (devMode) return undefined
      if (!keycloak) return undefined
      await keycloak.updateToken(30)
      return keycloak.token
    },
  }), [authenticated, keycloak, loading, roles])

  useEffect(() => configureTokenProvider(value.token), [value])

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth() {
  const context = useContext(AuthContext)
  if (!context) throw new Error('AuthProvider is missing')
  return context
}
