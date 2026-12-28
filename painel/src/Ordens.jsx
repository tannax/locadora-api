import { useDados, cadastrar, data } from './useDados.js'
import Selo from './Selo.jsx'

//ordens de servico//
export default function Ordens({ sessao, sair }) {
    const { listas, erro, enviando, enviar } = useDados(['/ordens-servico', '/equipamentos'], sessao, sair)
    if (!listas) return <p className={erro && 'erro'}>{erro || 'Carregando o servidor...'}</p>
    const [ordens, equipamentos] = listas

    return (
        <>
            <h1>Ordens de serviço</h1>
            <form onSubmit={e => cadastrar(e, '/ordens-servico', enviar)}>
                <label>Equipamento
                    <select name="equipamentoId" required>
                        <option value="">Escolha</option>
                        {equipamentos.filter(i => i.status === 'Disponivel')
                            .map(i => <option key={i.id} value={i.id}>{i.nome} ({i.numeroSerie})</option>)}
                    </select>
                </label>
                <label>Defeito<input name="defeito" maxLength={500} required /></label>
                <button disabled={enviando}>Abrir OS</button>
            </form>
            {erro && <p className="erro">{erro}</p>}
            <ul>
                {ordens.map(o => (
                    <li key={o.id}>
                        OS {o.id} · {equipamentos.find(i => i.id === o.equipamentoId)?.nome} · {o.defeito} <Selo valor={o.status} />
                        {o.custo != null && ` · R$ ${o.custo}`} · aberta em {data(o.abertaEm)}
                        {o.status !== 'Concluida' && (
                            <form onSubmit={e => cadastrar(e, `/ordens-servico/${o.id}/orcamento`, enviar)}>
                                <input name="custo" type="number" min="0" step="0.01" placeholder="Custo" required />
                                <button disabled={enviando}>Orçar</button>
                            </form>
                        )}
                        {o.status === 'Orcada' && (
                            <button disabled={enviando} onClick={() => enviar(`/ordens-servico/${o.id}/conclusao`)}>Concluir</button>
                        )}
                    </li>
                ))}
            </ul>
        </>
    )
}
