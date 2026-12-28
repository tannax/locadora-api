import { useEffect, useState } from 'react'
import { api } from './api.js'
import Selo from './Selo.jsx'
import Alugueis from './Alugueis.jsx'
import Ordens from './Ordens.jsx'
import Dashboard from './Dashboard.jsx'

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
        <main className="caixa login">
            <h1>Locadora</h1>
            <p>Entre para gerenciar aluguéis e manutenção.</p>
            <form onSubmit={enviar}>
                <label>Login<input name="login" required /></label>
                <label>Senha<input name="senha" type="password" required /></label>
                <button disabled={enviando}>{enviando ? 'Entrando...' : 'Entrar'}</button>
            </form>
            {erro && <p className="erro">{erro}</p>}
        </main>
    )
}

//cadastros do painel//
const secoes = {
    equipamentos: {
        titulo: 'Equipamentos',
        criam: ['Administrador'],
        veem: ['Administrador', 'Atendente', 'Tecnico'],
        campos: [
            { name: 'nome', rotulo: 'Nome', maxLength: 100 },
            { name: 'numeroSerie', rotulo: 'Número de série', maxLength: 50 },
            { name: 'valorDiaria', rotulo: 'Valor da diária', type: 'number', min: 1, max: 100000, step: '0.01' }
        ],
        linha: i => <><strong>{i.nome}</strong> ({i.numeroSerie}), R$ {i.valorDiaria} por dia <Selo valor={i.status} /></>
    },
    clientes: {
        titulo: 'Clientes',
        criam: ['Administrador', 'Atendente'],
        veem: ['Administrador', 'Atendente'],
        campos: [
            { name: 'nome', rotulo: 'Nome', maxLength: 100 },
            { name: 'email', rotulo: 'Email', type: 'email', maxLength: 150 },
            { name: 'telefone', rotulo: 'Telefone', type: 'tel', maxLength: 20 }
        ],
        linha: c => <><strong>{c.nome}</strong><br />{c.email}, {c.telefone}</>
    },
    alugueis: { titulo: 'Aluguéis', veem: ['Administrador', 'Atendente'], tela: Alugueis },
    ordens: { titulo: 'Ordens de serviço', veem: ['Administrador', 'Tecnico'], tela: Ordens },
    dashboard: { titulo: 'Dashboard', veem: ['Administrador'], tela: Dashboard }
}

//menu conforme o perfil//
function Inicio({ sessao, sair }) {
    const [atual, setAtual] = useState('equipamentos')
    const Tela = secoes[atual].tela ?? Secao
    const [aberto, setAberto] = useState(false)

    return (
        <main className="caixa">
            <header>
                <strong className="marca">Locadora</strong>
                <button className="sanduiche" aria-label="Menu" aria-expanded={aberto} onClick={() => setAberto(!aberto)}>
                    {aberto ? '✕' : '☰'}
                </button>
                <nav id="menu" className={aberto ? 'aberto' : ''}>
                    {Object.entries(secoes)
                        .filter(([, s]) => s.veem.includes(sessao.perfil))
                        .map(([id, s]) => (
                            <button key={id} aria-pressed={id === atual} onClick={() => { setAtual(id); setAberto(false) }}>{s.titulo}</button>
                        ))}
                </nav>
                <span>{sessao.perfil}</span>
                <button onClick={sair}>Sair</button>
            </header>
            <Tela key={atual} rota={'/' + atual} {...secoes[atual]} sessao={sessao} sair={sair} />
        </main>
    )
}

//lista e formulario//
function Secao({ titulo, rota, campos, criam, linha, sessao, sair }) {
    const [itens, setItens] = useState(null)
    const [pagina, setPagina] = useState(1)
    const [erro, setErro] = useState('')
    const [enviando, setEnviando] = useState(false)

    const falhou = falha => falha.status === 401 ? sair() : setErro(falha.message)
    const carregar = () => api(`${rota}?pagina=${pagina}`, { token: sessao.token }).then(setItens).catch(falhou)

    useEffect(() => { carregar() }, [pagina])

    async function salvar(e) {
        e.preventDefault()
        const form = e.target
        setErro('')
        setEnviando(true)
        try {
            await api(rota, { token: sessao.token, dados: Object.fromEntries(new FormData(form)) })
            form.reset()
            await carregar()
        } catch (falha) {
            falhou(falha)
        }
        setEnviando(false)
    }

    return (
        <>
            <h1>{titulo}</h1>
            {criam.includes(sessao.perfil) && (
                <form onSubmit={salvar}>
                    {campos.map(({ rotulo, ...campo }) => (
                        <label key={campo.name}>{rotulo}<input {...campo} required /></label>
                    ))}
                    <button disabled={enviando}>{enviando ? 'Salvando...' : 'Cadastrar'}</button>
                </form>
            )}
            {erro && <p className="erro">{erro}</p>}
            {!itens && !erro && <p>Carregando o servidor...</p>}
            {itens?.length === 0 && <p>Nada para mostrar.</p>}
            <ul>{itens?.map(i => <li key={i.id}>{linha(i)}</li>)}</ul>
            <button disabled={pagina === 1} onClick={() => setPagina(pagina - 1)}>Anterior</button>{' '}
            <button disabled={!itens || itens.length < 20} onClick={() => setPagina(pagina + 1)}>Próxima</button>
        </>
    )
}
