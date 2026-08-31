import Keycloak from 'keycloak-js'
import { createContext, useContext, useEffect, useMemo, useState, type ReactNode } from 'react'
import { configureTokenProvider } from '../api/client'

type AuthState = {
  authenticated: boolean
  loading: boolean
  error?: string
  roles: string[]
  login: () => void
  logout: () => void
  token: () => Promise<string | undefined>
}

const AuthContext = createContext<AuthState | undefined>(undefined)
const devMode = import.meta.env.VITE_AUTH_MODE === 'development'
let keycloakInstance: Keycloak | null = null
let keycloakInitPromise: Promise<Keycloak> | null = null

function getKeycloak() {
  keycloakInstance ??= new Keycloak({
    url: import.meta.env.VITE_KEYCLOAK_URL ?? 'http://localhost:8080',
    realm: import.meta.env.VITE_KEYCLOAK_REALM ?? 'soluremant',
    clientId: import.meta.env.VITE_KEYCLOAK_CLIENT_ID ?? 'soluremant-web',
  })
  return keycloakInstance
}

async function initializeKeycloak() {
  if (!keycloakInitPromise) {
    const kc = getKeycloak()
    keycloakInitPromise = kc.init({
      onLoad: 'login-required',
      pkceMethod: 'S256',
      checkLoginIframe: false,
      redirectUri: window.location.origin + window.location.pathname,
    }).then(() => kc).catch((reason: unknown) => {
      keycloakInitPromise = null
      keycloakInstance = null
      throw reason
    })
  }
  return keycloakInitPromise
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [keycloak, setKeycloak] = useState<Keycloak | null>(null)
  const [loading, setLoading] = useState(!devMode)
  const [authenticated, setAuthenticated] = useState(devMode)
  const [error, setError] = useState<string | undefined>()
  const [roles, setRoles] = useState<string[]>(devMode ? ['Administrator', 'Manager', 'Viewer'] : [])

  useEffect(() => {
    if (devMode) return
    let active = true
    initializeKeycloak()
      .then((kc) => {
        if (!active) return
        configureTokenProvider(async () => {
          await kc.updateToken(30)
          return kc.token
        })
        setKeycloak(kc)
        setAuthenticated(kc.authenticated ?? false)
        setRoles(kc.realmAccess?.roles ?? [])
      })
      .catch((reason: unknown) => {
        if (!active) return
        if (window.location.search || window.location.hash) {
          window.history.replaceState(null, document.title, window.location.pathname)
        }
        setAuthenticated(false)
        setError(reason instanceof Error ? reason.message : 'No se pudo completar el inicio de sesion.')
      })
      .finally(() => {
        if (active) setLoading(false)
      })

    return () => { active = false }
  }, [])

  const value = useMemo<AuthState>(() => ({
    authenticated,
    error,
    loading,
    roles,
    login: () => { if (devMode) setAuthenticated(true); else void (keycloak ?? getKeycloak()).login({ redirectUri: window.location.origin + window.location.pathname }) },
    logout: () => { if (devMode) setAuthenticated(false); else void keycloak?.logout({ redirectUri: window.location.origin }) },
    token: async () => {
      if (devMode) return undefined
      if (!keycloak) return undefined
      await keycloak.updateToken(30)
      return keycloak.token
    },
  }), [authenticated, error, keycloak, loading, roles])

  useEffect(() => configureTokenProvider(value.token), [value])

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth() {
  const context = useContext(AuthContext)
  if (!context) throw new Error('AuthProvider is missing')
  return context
}
