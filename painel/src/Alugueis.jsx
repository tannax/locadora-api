import { useDados, cadastrar, data } from './useDados.js'
import Selo from './Selo.jsx'

//reserva, retirada e devolucao//
export default function Alugueis({ sessao, sair }) {
    const { listas, erro, enviando, enviar } = useDados(['/alugueis', '/clientes', '/equipamentos'], sessao, sair)
    if (!listas) return <p className={erro && 'erro'}>{erro || 'Carregando o servidor...'}</p>
    const [alugueis, clientes, equipamentos] = listas
    const nome = (lista, id) => lista.find(x => x.id === id)?.nome

    const acao = (a, caminho, texto) => (
        <button disabled={enviando} onClick={() => enviar(`/alugueis/${a.id}/${caminho}`)}>{texto}</button>
    )

    return (
        <>
            <h1>Aluguéis</h1>
            <form onSubmit={e => cadastrar(e, '/alugueis', enviar)}>
                <label>Cliente
                    <select name="clienteId" required>
                        <option value="">Escolha</option>
                        {clientes.map(c => <option key={c.id} value={c.id}>{c.nome}</option>)}
                    </select>
                </label>
                <label>Equipamento
                    <select name="equipamentoId" required>
                        <option value="">Escolha</option>
                        {equipamentos.map(i => <option key={i.id} value={i.id}>{i.nome} ({i.numeroSerie})</option>)}
                    </select>
                </label>
                <label>Início<input name="inicio" type="date" required /></label>
                <label>Fim previsto<input name="fimPrevisto" type="date" required /></label>
                <button disabled={enviando}>Reservar</button>
            </form>
            {erro && <p className="erro">{erro}</p>}
            <ul>
                {alugueis.map(a => (
                    <li key={a.id}>
                        {nome(clientes, a.clienteId)} · {nome(equipamentos, a.equipamentoId)} · {data(a.inicio)} a {data(a.fimPrevisto)}{' '}
                        {a.cancelado ? <Selo valor="Cancelado" />
                            : a.devolvidoEm ? <><Selo valor="Devolvido" /> total R$ {a.total}</>
                            : a.retiradoEm ? <>{acao(a, 'devolucao', 'Devolver')} {acao(a, 'devolucao?comDefeito=true', 'Devolver com defeito')}</>
                            : <>{acao(a, 'retirada', 'Retirar')} {acao(a, 'cancelamento', 'Cancelar')}</>}
                    </li>
                ))}
            </ul>
        </>
    )
}
