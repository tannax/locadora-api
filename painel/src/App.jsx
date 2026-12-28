import { useEffect, useState } from 'react'
import { api } from './api.js'

export default function App() {
    const [sessao, setSessao] = useState(() => JSON.parse(sessionStorage.getItem('sessao')))

    function entrar(nova) {
        sessionStorage.setItem('sessao', JSON.stringify(nova))
        setSessao(nova)
    }

    function sair() {
        sessionStorage.removeItem('sessao')
        setSessao(null)
    }

    return sessao ? <Inicio sessao={sessao} sair={sair} /> : <Login entrar={entrar} />
}

//tela de login//
function Login({ entrar }) {
    const [erro, setErro] = useState('')
    const [enviando, setEnviando] = useState(false)

    async function enviar(e) {
        e.preventDefault()
        setErro('')
        setEnviando(true)
        try {
            const dados = Object.fromEntries(new FormData(e.target))
            entrar(await api('/login', { dados }))
        } catch (falha) {
            setErro(falha.message)
        }
        setEnviando(false)
    }

    return (
        <main className="caixa">
            <h1>Locadora</h1>
            <form onSubmit={enviar}>
                <label>Login<input name="login" required /></label>
                <label>Senha<input name="senha" type="password" required /></label>
                <button disabled={enviando}>{enviando ? 'Entrando...' : 'Entrar'}</button>
            </form>
            {erro && <p className="erro">{erro}</p>}
        </main>
    )
}

//tela inicial com os equipamentos//
function Inicio({ sessao, sair }) {
    const [itens, setItens] = useState(null)
    const [erro, setErro] = useState('')

    useEffect(() => {
        api('/equipamentos', { token: sessao.token })
            .then(setItens)
            .catch(falha => falha.status === 401 ? sair() : setErro(falha.message))
    }, [])

    return (
        <main className="caixa">
            <header>
                <h1>Equipamentos</h1>
                <span>{sessao.perfil}</span>
                <button onClick={sair}>Sair</button>
            </header>
            {erro && <p className="erro">{erro}</p>}
            {!itens && !erro && <p>Carregando o servidor...</p>}
            {itens?.length === 0 && <p>Nenhum equipamento cadastrado.</p>}
            <ul>
                {itens?.map(i => (
                    <li key={i.id}>
                        <strong>{i.nome}</strong> ({i.numeroSerie}) · R$ {i.valorDiaria}/dia · {i.status}
                    </li>
                ))}
            </ul>
        </main>
    )
}
