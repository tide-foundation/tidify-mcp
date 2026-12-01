import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import './styles/index.css'
import App from './App.tsx'
import { TideCloakContextProvider, useTideCloak, Authenticated, Unauthenticated } from '@tidecloak/react'
import tidecloakConfig from "../tidecloak.json"

// DPoP binds the access token to a key held in this browser, so a stolen token can't be replayed elsewhere.
// "strict" makes startup fail if the realm stops advertising DPoP support, rather than silently falling back to plain
// bearer tokens. Any API that receives this token must accept "Authorization: DPoP <token>" and check the DPoP proof.
const config = { 
  ...tidecloakConfig, 
  // dpopConfig: { 
  //   mode: "strict", 
  //   alg: "ES256" 
  // } 
}

function Welcome() {
  const { login } = useTideCloak();
  return (
    <div>
      <h1>Hello!</h1>
      <p>Please authenticate yourself!</p>
      <p><button onClick={login}>Login</button></p>
    </div>
  );
}

// <Unauthenticated> would otherwise show while TideCloak is still starting up, and clicking Login then fails
function AuthGate() {
  const { isInitializing } = useTideCloak();
  if (isInitializing) return <p>Loading…</p>;

  return (
    <>
      <Authenticated>
        <App/>
      </Authenticated>
      <Unauthenticated>
        <Welcome/>
      </Unauthenticated>
    </>
  );
}

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <TideCloakContextProvider config={config}>
      <AuthGate/>
    </TideCloakContextProvider>
  </StrictMode>,
)
