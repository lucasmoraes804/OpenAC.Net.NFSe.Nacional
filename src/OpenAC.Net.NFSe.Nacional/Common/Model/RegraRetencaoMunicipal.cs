using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using OpenAC.Net.NFSe.Nacional.Common.Types;

namespace OpenAC.Net.NFSe.Nacional.Common.Model;

/// <summary>
/// Regra de retenção do ISSQN cadastrada pelo município de incidência, usada pelo Sistema Nacional
/// para validar o tpRetISSQN da DPS (rejeição E0657).
/// </summary>
public sealed class RegraRetencaoMunicipal
{
    /// <summary>Descrição da regra, normalmente o texto da legislação municipal.</summary>
    [JsonPropertyName("descricao")]
    public string Descricao { get; set; } = string.Empty;

    /// <summary>Data de início da vigência da regra.</summary>
    [JsonPropertyName("dataInicioVigencia")]
    public DateTime DataInicioVigencia { get; set; }

    /// <summary>Data de fim da vigência da regra; <c>null</c> quando a vigência está em aberto.</summary>
    [JsonPropertyName("dataFimVigencia")]
    public DateTime? DataFimVigencia { get; set; }

    /// <summary>Responsáveis pela retenção previstos na regra (tomador e/ou intermediário).</summary>
    [JsonPropertyName("tiposRetencao")]
    public List<TipoRetencaoISSQN> TiposRetencao { get; set; } = [];

    /// <summary>
    /// Serviços abrangidos pela regra. Lista vazia indica regra sem serviço parametrizado,
    /// que vale para qualquer serviço.
    /// </summary>
    [JsonPropertyName("servicos")]
    public List<ServicoRetencaoMunicipal> Servicos { get; set; } = [];

    /// <summary>Valor mínimo do serviço para haver retenção; <c>null</c> quando não há limite.</summary>
    [JsonPropertyName("valorServico")]
    public decimal? ValorServico { get; set; }

    /// <summary>A regra não se aplica a prestadores não optantes pelo Simples Nacional localizados no município.</summary>
    [JsonPropertyName("naoAplicarPrestNaoOpt")]
    public bool NaoAplicarPrestadorNaoOptante { get; set; }

    /// <summary>A regra não se aplica a prestadores optantes pelo Simples Nacional (ME/EPP) localizados no município.</summary>
    [JsonPropertyName("naoAplicarPrestMeEpp")]
    public bool NaoAplicarPrestadorMeEpp { get; set; }

    /// <summary>A regra se estende a qualquer tomador ou intermediário pessoa física (CPF).</summary>
    [JsonPropertyName("aplicarCPF")]
    public bool AplicarCpf { get; set; }

    /// <summary>A regra não se aplica a tomadores ou intermediários optantes pelo Simples Nacional (ME/EPP) localizados no município.</summary>
    [JsonPropertyName("naoAplicarTomaInterMeEpp")]
    public bool NaoAplicarTomadorIntermediarioMeEpp { get; set; }

    /// <summary>A regra não se aplica a tomadores ou intermediários localizados em outro município.</summary>
    [JsonPropertyName("naoAplicarTomaInterEmOutroMun")]
    public bool NaoAplicarTomadorIntermediarioOutroMunicipio { get; set; }

    /// <summary>Indica se a regra está vigente na data de competência, com início e fim inclusivos.</summary>
    /// <param name="competencia">Data de competência da DPS.</param>
    /// <returns><see langword="true"/> quando a competência está dentro da vigência da regra.</returns>
    public bool Vigente(DateTime competencia) =>
        VigenciaParametroMunicipal.EstaVigente(DataInicioVigencia, DataFimVigencia, competencia);

    /// <summary>
    /// Indica se a regra, vigente na competência, abrange o serviço informado. Regra sem serviço
    /// parametrizado abrange qualquer serviço.
    /// </summary>
    /// <param name="codigoTributacaoNacional">Código de tributação nacional (cTribNac) do serviço, com ou sem pontuação.</param>
    /// <param name="competencia">Data de competência da DPS.</param>
    /// <returns><see langword="true"/> quando a regra e o serviço estão vigentes na competência.</returns>
    public bool AbrangeServico(string codigoTributacaoNacional, DateTime competencia)
    {
        if (!Vigente(competencia))
            return false;

        if (Servicos.Count == 0)
            return true;

        var codigo = new string((codigoTributacaoNacional ?? string.Empty).Where(char.IsDigit).ToArray());
        return Servicos.Any(x => x.CodigoTributacaoNacional == codigo && x.Vigente(competencia));
    }
}
