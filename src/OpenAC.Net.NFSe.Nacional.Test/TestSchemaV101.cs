using System.Text.RegularExpressions;
using System.Xml.Linq;
using OpenAC.Net.DFe.Core;
using OpenAC.Net.DFe.Core.Common;
using OpenAC.Net.DFe.Core.Extensions;
using OpenAC.Net.NFSe.Nacional.Common.Model;
using OpenAC.Net.NFSe.Nacional.Common.Types;

namespace OpenAC.Net.NFSe.Nacional.Test;

/// <summary>
/// Testes de conformidade com o schema v1.01 que rodam offline: não exigem <c>.env</c>,
/// certificado digital nem acesso aos webservices.
/// </summary>
/// <remarks>
/// <c>TCDPS</c> declara <c>ds:Signature</c> com <c>minOccurs="0"</c>, então uma DPS não assinada
/// valida contra <c>DPS_v1.01.xsd</c>. Isso permite cobrir a serialização sem depender de
/// infraestrutura externa.
/// </remarks>
public class TestSchemaV101
{
    /// <summary>CNPJ alfanumérico, formato admitido pelo TSCNPJ a partir do layout v1.01.</summary>
    private const string CnpjAlfanumericoPrestador = "12ABC678000199";

    private const string CnpjAlfanumericoTomador = "98XYZ432000188";

    private const string CodMunicipio = "3550308";

    /// <summary>Padrão <c>TSIdDPS</c> do <c>tiposSimples_v1.01.xsd</c>.</summary>
    private static readonly Regex RegexIdDps =
        new(@"^DPS[0-9]{7}(1[0-9]{14}|2[0-9A-Z]{14})[0-9]{20}$", RegexOptions.CultureInvariant);

    private static string CaminhoSchemaDps =>
        Path.Combine(AppContext.BaseDirectory, "Schemas", VersaoNFSe.Ve101.GetDFeValue(), "Homologacao", "DPS_v1.01.xsd");

    private static string CaminhoSchemaDpsProducao =>
        Path.Combine(AppContext.BaseDirectory, "Schemas", VersaoNFSe.Ve101.GetDFeValue(), "Producao", "DPS_v1.01.xsd");

    [Test]
    public async Task DpsComCnpjAlfanumerico_PreservaLetrasNoXml()
    {
        var dps = MontarDps();
        dps.GerarId();

        var xml = dps.GetXml();

        await Assert.That(xml).Contains($"<CNPJ>{CnpjAlfanumericoPrestador}</CNPJ>");
        await Assert.That(xml).Contains($"<CNPJ>{CnpjAlfanumericoTomador}</CNPJ>");
    }

    [Test]
    public async Task DpsComCnpjAlfanumerico_ValidaContraSchemaV101()
    {
        var dps = MontarDps();
        dps.GerarId();

        var xml = dps.GetXml();

        await Assert.That(File.Exists(CaminhoSchemaDps)).IsTrue();

        var valido = XmlSchemaValidation.ValidarXml(XmlSemAssinatura(xml), CaminhoSchemaDps, out var erros, out _);

        await Assert.That(valido).IsTrue().Because(string.Join(" | ", erros));
    }

    [Test]
    public async Task DocDedRed_UsaNomesDeElementoDoTCDocDedRed()
    {
        var dps = MontarDps();
        dps.Informacoes.TipoAmbiente = DFeTipoAmbiente.Producao;
        dps.Informacoes.DhEmissao = new DateTimeOffset(2026, 10, 1, 12, 0, 0, TimeSpan.FromHours(-3));
        // TCInfoDedRed é um xs:choice: pDR, vDR ou documentos - preencher apenas um.
        dps.Informacoes.Valores.ValoresDeducaoReducao = new ValoresDeducaoReducao
        {
            Documentos = new()
            {
                new DocumentoDeducaoReducao
                {
                    ChaveNFe = new string('1', 6) + CnpjAlfanumericoTomador + new string('2', 24),
                    TipoDeducaoReducao = TipoDeducaoReducao.Materiais,
                    DataEmissao = DateTime.Today,
                    ValorDedutivelRedutivel = 10,
                    ValorReducaoDeducao = 10
                }
            }
        };
        dps.GerarId();

        var xml = dps.GetXml();

        await Assert.That(xml).Contains("<chNFe>");
        await Assert.That(xml).Contains("<tpDedRed>");

        var valido = XmlSchemaValidation.ValidarXml(XmlSemAssinatura(xml), CaminhoSchemaDpsProducao, out var erros, out _);

        await Assert.That(valido).IsTrue().Because(string.Join(" | ", erros));
    }

    [Test]
    public async Task ExigSusp_SerializaNaOrdemDoTCTribMunicipalEValidaNoSchema()
    {
        // TSNumProcExigSuspensa: exatamente 30 dígitos.
        const string numeroProcesso = "012345678901234567890123456789";

        var dps = MontarDps();
        dps.Informacoes.Valores.Tributos.Municipal.ISSQN = TributoISSQN.Imunidade;
        dps.Informacoes.Valores.Tributos.Municipal.TipoImunidade = TipoImunidade.CF88Art150VIb;
        dps.Informacoes.Valores.Tributos.Municipal.Suspensao = new ExigibilidadeSuspensa
        {
            TipoSuspensao = TipoSuspensao.PorDecisaoJudicial,
            NumeroProcesso = numeroProcesso
        };
        dps.GerarId();

        var xml = dps.GetXml();

        await Assert.That(xml).Contains("<exigSusp>");
        await Assert.That(xml).Contains("<tpSusp>1</tpSusp>");
        await Assert.That(xml).Contains($"<nProcesso>{numeroProcesso}</nProcesso>");

        // Ordem dos filhos conforme TCTribMunicipal: tribISSQN, cPaisResult?, tpImunidade?, exigSusp?, BM?, tpRetISSQN, pAliq?
        var tribMun = XElement.Parse(xml).Descendants().Single(e => e.Name.LocalName == "tribMun");
        var ordem = string.Join(",", tribMun.Elements().Select(e => e.Name.LocalName));
        await Assert.That(ordem).IsEqualTo("tribISSQN,tpImunidade,exigSusp,tpRetISSQN");

        var valido = XmlSchemaValidation.ValidarXml(XmlSemAssinatura(xml), CaminhoSchemaDps, out var erros, out _);
        await Assert.That(valido).IsTrue().Because(string.Join(" | ", erros));

        var lida = Dps.ReadFromXml(XElement.Parse(xml));
        var suspensao = lida?.Informacoes.Valores.Tributos?.Municipal.Suspensao;
        await Assert.That(suspensao).IsNotNull();
        await Assert.That(suspensao!.TipoSuspensao).IsEqualTo(TipoSuspensao.PorDecisaoJudicial);
        await Assert.That(suspensao.NumeroProcesso).IsEqualTo(numeroProcesso);
    }

    [Test]
    public async Task ExigSusp_NProcessoCurto_CompletaComZerosAEsquerdaEValidaNoSchema()
    {
        var dps = MontarDps();
        dps.Informacoes.Valores.Tributos.Municipal.Suspensao = new ExigibilidadeSuspensa
        {
            TipoSuspensao = TipoSuspensao.PorProcessoAdministrativo,
            NumeroProcesso = "12345"
        };
        dps.GerarId();

        var xml = dps.GetXml();

        await Assert.That(xml).Contains("<tpSusp>2</tpSusp>");
        await Assert.That(xml).Contains($"<nProcesso>{new string('0', 25)}12345</nProcesso>");

        var documento = XElement.Parse(xml);
        documento.Descendants().Where(e => e.Name.LocalName == "Signature").Remove();
        var valido = XmlSchemaValidation.ValidarXml(documento.ToString(), CaminhoSchemaDps, out var erros, out _);
        await Assert.That(valido).IsTrue().Because(string.Join(" | ", erros));
    }

    [Test]
    public async Task CnpjComFormatacao_EhNormalizadoParaAlfanumerico()
    {
        var pessoa = new InfoPessoaNFSe { CNPJ = "12.ABC.678/0001-99" };

        await Assert.That(pessoa.CNPJ).IsEqualTo(CnpjAlfanumericoPrestador);
    }

    [Test]
    public async Task GerarId_ComCnpj_MontaIdTipo2Com45Posicoes()
    {
        var dps = MontarDps();
        dps.Informacoes.Serie = "13";
        dps.Informacoes.NumeroDps = "7";

        dps.GerarId();

        var id = dps.Informacoes.Id;

        await Assert.That(id.Length).IsEqualTo(45);
        await Assert.That(id.Substring(0, 3)).IsEqualTo("DPS");
        await Assert.That(id.Substring(3, 7)).IsEqualTo(CodMunicipio);
        await Assert.That(id.Substring(10, 1)).IsEqualTo("2");
        await Assert.That(id.Substring(11, 14)).IsEqualTo(CnpjAlfanumericoPrestador);
        await Assert.That(id.Substring(25, 5)).IsEqualTo("00013");
        await Assert.That(id.Substring(30, 15)).IsEqualTo("000000000000007");
        await Assert.That(RegexIdDps.IsMatch(id)).IsTrue();
    }

    [Test]
    public async Task GerarId_ComCpf_MontaIdTipo1Com45Posicoes()
    {
        var dps = MontarDps();
        dps.Informacoes.Prestador.CNPJ = null;
        dps.Informacoes.Prestador.CPF = "12345678909";
        dps.Informacoes.Serie = "1";
        dps.Informacoes.NumeroDps = "1";

        dps.GerarId();

        var id = dps.Informacoes.Id;

        await Assert.That(id.Length).IsEqualTo(45);
        await Assert.That(id.Substring(10, 1)).IsEqualTo("1");
        await Assert.That(id.Substring(11, 14)).IsEqualTo("00012345678909");
        await Assert.That(id.Substring(25, 5)).IsEqualTo("00001");
        await Assert.That(id.Substring(30, 15)).IsEqualTo("000000000000001");
        await Assert.That(RegexIdDps.IsMatch(id)).IsTrue();
    }

    [Test]
    public async Task GerarId_ComIdJaInformado_NaoSobrescreve()
    {
        var dps = MontarDps();
        dps.Informacoes.Id = "DPS35503082" + CnpjAlfanumericoPrestador + "0001300000000000007";

        var original = dps.Informacoes.Id;
        dps.GerarId();

        await Assert.That(dps.Informacoes.Id).IsEqualTo(original);
    }

    [Test]
    public async Task DocAjusteBC_UsaNomesDeElementoDoTCDocAjusteBC_EValidaNoSchemaHomologacao()
    {
        var dps = MontarDps();
        dps.Informacoes.Valores.ValoresAjusteBC = new ValoresAjusteBC
        {
            Documentos = new()
            {
                new DocumentoAjusteBC
                {
                    TipoAjusteBC = RTCTpAjusteBC.ProfissionalParceiro,
                    ValorTotalDocumento = 150.00m,
                    ValorAjusteAplicado = 100.00m,
                    DataEmissaoDocumento = DateTime.Today,
                    DocumentoFeNacional = new RTCListaDocDFe
                    {
                        TipoChaveDFe = RTCTipoChaveDFe.NFe,
                        ChaveDFe = new string('1', 6) + CnpjAlfanumericoTomador + new string('2', 24)
                    }
                }
            }
        };
        dps.GerarId();

        var xml = dps.GetXml();

        await Assert.That(xml).Contains("<vAjusteBC>");
        await Assert.That(xml).Contains("<docAjusteBC>");
        await Assert.That(xml).Contains("<tpAjusteBC>9</tpAjusteBC>");
        await Assert.That(xml).Contains("<vTotDoc>150.00</vTotDoc>");
        await Assert.That(xml).Contains("<vAjusteAplic>100.00</vAjusteAplic>");

        var valido = XmlSchemaValidation.ValidarXml(XmlSemAssinatura(xml), CaminhoSchemaDps, out var erros, out _);
        await Assert.That(valido).IsTrue().Because(string.Join(" | ", erros));

        var lida = Dps.ReadFromXml(XElement.Parse(xml));
        var doc = lida?.Informacoes.Valores.ValoresAjusteBC?.Documentos?.SingleOrDefault();
        await Assert.That(doc).IsNotNull();
        await Assert.That(doc!.TipoAjusteBC).IsEqualTo(RTCTpAjusteBC.ProfissionalParceiro);
        await Assert.That(doc.ValorTotalDocumento).IsEqualTo(150.00m);
        await Assert.That(doc.ValorAjusteAplicado).IsEqualTo(100.00m);
    }

    [Test]
    public async Task DpsV101_ProducaoEHomologacao_UsamLeiautesDistintosNaMesmaData()
    {
        // 1. Produção 1.01 (NT 004) -> Layout Produção (xDescServ antes de cNBS, sem finNFSe em infDPS, gIBSCBS em trib)
        var dpsAntes = MontarDps();
        dpsAntes.Informacoes.TipoAmbiente = DFeTipoAmbiente.Producao;
        dpsAntes.Informacoes.DhEmissao = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.FromHours(-3));
        dpsAntes.Informacoes.Servico.Informacoes.CodNBS = "101010000";
        dpsAntes.Informacoes.Servico.Informacoes.CodInterno = "INT01";
        dpsAntes.Informacoes.IBSCBS = new RTCInfoIBSCBS
        {
            FinalidadeNFSe = RTCFinNFSe.Regular,
            IndicadorUsoFinal = RTCIndFinal.Nao,
            CodigoIndicadorOperacao = "100301",
            IndicadorDestinatario = RTCIndDest.ProprioTomador,
            Valores = new RTCInfoValoresIBSCBS
            {
                Tributos = new RTCInfoTributosIBSCBS
                {
                    CodigoSituacaoTributaria = "001",
                    CodigoClassificacaoTributaria = "000001"
                }
            }
        };
        dpsAntes.GerarId();

        var xmlAntes = dpsAntes.GetXml();
        var cServAntes = XElement.Parse(xmlAntes).Descendants().Single(e => e.Name.LocalName == "cServ");
        var ordemAntes = string.Join(",", cServAntes.Elements().Select(e => e.Name.LocalName));
        await Assert.That(ordemAntes).IsEqualTo("cTribNac,cTribMun,xDescServ,cNBS,cIntContrib");
        await Assert.That(xmlAntes).Contains("<gIBSCBS>");

        var validoProducao = XmlSchemaValidation.ValidarXml(XmlSemAssinatura(xmlAntes), CaminhoSchemaDpsProducao, out var errosProd, out _);
        await Assert.That(validoProducao).IsTrue().Because(string.Join(" | ", errosProd));

        // 2. Homologação 1.01 -> Layout NT 009 (xDescServ no fim de cServ, finNFSe em infDPS, CST/cClassTrib direto em trib)
        var dpsDepois = MontarDps();
        dpsDepois.Informacoes.TipoAmbiente = DFeTipoAmbiente.Homologacao;
        dpsDepois.Informacoes.DhEmissao = dpsAntes.Informacoes.DhEmissao;
        dpsDepois.Informacoes.Servico.Informacoes.CodNBS = "101010000";
        dpsDepois.Informacoes.Servico.Informacoes.CodInterno = "INT01";
        dpsDepois.Informacoes.IBSCBS = new RTCInfoIBSCBS
        {
            FinalidadeNFSe = RTCFinNFSe.Regular,
            IndicadorUsoFinal = RTCIndFinal.Nao,
            CodigoIndicadorOperacao = "100301",
            IndicadorDestinatario = RTCIndDest.ProprioTomador,
            Valores = new RTCInfoValoresIBSCBS
            {
                Tributos = new RTCInfoTributosIBSCBS
                {
                    CodigoSituacaoTributaria = "001",
                    CodigoClassificacaoTributaria = "000001"
                }
            }
        };
        dpsDepois.GerarId();

        var xmlDepois = dpsDepois.GetXml();
        var cServDepois = XElement.Parse(xmlDepois).Descendants().Single(e => e.Name.LocalName == "cServ");
        var ordemDepois = string.Join(",", cServDepois.Elements().Select(e => e.Name.LocalName));
        await Assert.That(ordemDepois).IsEqualTo("cTribNac,cTribMun,cNBS,cIntContrib,xDescServ");
        await Assert.That(xmlDepois).DoesNotContain("<gIBSCBS>");

        var validoHomolog = XmlSchemaValidation.ValidarXml(XmlSemAssinatura(xmlDepois), CaminhoSchemaDps, out var errosHomolog, out _);
        await Assert.That(validoHomolog).IsTrue().Because(string.Join(" | ", errosHomolog));
    }

    /// <summary>
    /// regApIBSCBSSN e cAtvSN (NT 009, Anexo VI v1.04.02) são opcionais: sem valor ficam fora do XML e a DPS de um
    /// optante do Simples continua válida nos XSD 1.01 de homologação e de produção, que ainda não os conhecem.
    /// </summary>
    [Test]
    [Arguments(DFeTipoAmbiente.Homologacao)]
    [Arguments(DFeTipoAmbiente.Producao)]
    public async Task Dps_OptanteSimplesSemCamposNT009_ValidaNoSchemaAtual(DFeTipoAmbiente ambiente)
    {
        var dps = MontarDpsOptanteSimples();
        dps.Informacoes.TipoAmbiente = ambiente;
        dps.GerarId();

        var xml = dps.GetXml();

        await Assert.That(xml).DoesNotContain("regApIBSCBSSN");
        await Assert.That(xml).DoesNotContain("cAtvSN");

        var schema = ambiente == DFeTipoAmbiente.Producao ? CaminhoSchemaDpsProducao : CaminhoSchemaDps;
        var valido = XmlSchemaValidation.ValidarXml(XmlSemAssinatura(xml), schema, out var erros, out _);
        await Assert.That(valido).IsTrue().Because(string.Join(" | ", erros));
    }

    /// <summary>
    /// Preenchidos, os campos saem na posição do leiaute (regApIBSCBSSN logo após regApTribSN; cAtvSN entre cNBS e
    /// cIntContrib, com 2 dígitos) e a leitura os devolve.
    /// </summary>
    [Test]
    public async Task Dps_ComCamposNT009_SerializaNaOrdemDoLeiauteELe()
    {
        var dps = MontarDpsOptanteSimples();
        dps.Informacoes.Prestador.Regime.RegimeApuracaoIBSCBS = RegimeApuracaoIBSCBS.CBSPeloSNIBSRegular;
        dps.Informacoes.Servico.Informacoes.CodNBS = "101010000";
        dps.Informacoes.Servico.Informacoes.CodAtividadeSimplesNacional = "7";
        dps.Informacoes.Servico.Informacoes.CodInterno = "INT01";
        dps.GerarId();

        var xml = dps.GetXml();
        var documento = XElement.Parse(xml);

        var regTrib = documento.Descendants().Single(e => e.Name.LocalName == "regTrib");
        await Assert.That(string.Join(",", regTrib.Elements().Select(e => e.Name.LocalName)))
            .IsEqualTo("opSimpNac,regApTribSN,regApIBSCBSSN,regEspTrib");
        await Assert.That(regTrib.Elements().Single(e => e.Name.LocalName == "regApIBSCBSSN").Value).IsEqualTo("2");

        var cServ = documento.Descendants().Single(e => e.Name.LocalName == "cServ");
        await Assert.That(string.Join(",", cServ.Elements().Select(e => e.Name.LocalName)))
            .IsEqualTo("cTribNac,cTribMun,cNBS,cAtvSN,cIntContrib,xDescServ");
        await Assert.That(cServ.Elements().Single(e => e.Name.LocalName == "cAtvSN").Value).IsEqualTo("07");

        var lida = Dps.Load(xml).Informacoes;
        await Assert.That(lida.Prestador.Regime.RegimeApuracaoIBSCBS).IsEqualTo(RegimeApuracaoIBSCBS.CBSPeloSNIBSRegular);
        await Assert.That(lida.Servico.Informacoes.CodAtividadeSimplesNacional).IsEqualTo("07");
    }

    /// <summary>
    /// Enquanto o XSD com a NT 009 (Anexo VI v1.04.02) não é publicado, a DPS com os campos novos preenchidos é
    /// recusada pela validação local. Quando o schema oficial for incluído, este teste deve passar a validar.
    /// </summary>
    [Test]
    public async Task Dps_ComCamposNT009_AindaRecusadaPeloSchemaHomologacaoAtual()
    {
        var dps = MontarDpsOptanteSimples();
        dps.Informacoes.Prestador.Regime.RegimeApuracaoIBSCBS = RegimeApuracaoIBSCBS.IBSCBSPeloSN;
        dps.Informacoes.Servico.Informacoes.CodAtividadeSimplesNacional = "07";
        dps.GerarId();

        var valido = XmlSchemaValidation.ValidarXml(XmlSemAssinatura(dps.GetXml()), CaminhoSchemaDps, out var erros, out _);

        await Assert.That(valido).IsFalse();
        await Assert.That(string.Join(" | ", erros)).Contains("regApIBSCBSSN");
    }

    /// <summary>
    /// xPed e gItemPed já constam do XSD 1.01 (TCInfoCompl): saem entre docRef e xInfComp e validam nos schemas
    /// de homologação e de produção.
    /// </summary>
    [Test]
    [Arguments(DFeTipoAmbiente.Homologacao)]
    [Arguments(DFeTipoAmbiente.Producao)]
    public async Task InfoCompl_ComPedidoEItens_SerializaNaOrdemEValidaNoSchemaAtual(DFeTipoAmbiente ambiente)
    {
        var dps = MontarDps();
        dps.Informacoes.TipoAmbiente = ambiente;
        dps.Informacoes.Servico.InformacoesComplementares = new InformacoesComplementares
        {
            DocRef = "CONTRATO-15",
            NumeroPedido = "PC-2026/0042",
            ItensPedido = ["10", "20"],
            Informacoes = "Observacao livre"
        };
        dps.GerarId();

        var xml = dps.GetXml();

        var infoCompl = XElement.Parse(xml).Descendants().Single(e => e.Name.LocalName == "infoCompl");
        await Assert.That(string.Join(",", infoCompl.Elements().Select(e => e.Name.LocalName)))
            .IsEqualTo("docRef,xPed,gItemPed,xInfComp");
        await Assert.That(infoCompl.Elements().Single(e => e.Name.LocalName == "gItemPed").Elements().Select(e => e.Value))
            .IsEquivalentTo(new[] { "10", "20" });

        var schema = ambiente == DFeTipoAmbiente.Producao ? CaminhoSchemaDpsProducao : CaminhoSchemaDps;
        var valido = XmlSchemaValidation.ValidarXml(XmlSemAssinatura(xml), schema, out var erros, out _);
        await Assert.That(valido).IsTrue().Because(string.Join(" | ", erros));

        var lida = Dps.Load(xml).Informacoes.Servico.InformacoesComplementares!;
        await Assert.That(lida.NumeroPedido).IsEqualTo("PC-2026/0042");
        await Assert.That(lida.ItensPedido!).IsEquivalentTo(new[] { "10", "20" });
    }

    /// <summary>
    /// Com os grupos da NT 009 ainda ausentes do XSD (notas de ajuste, ZFM/ALC, doação, estorno, pagamento
    /// antecipado e pagamentos vinculados) nulos, a DPS com IBS/CBS continua igual e válida no XSD de homologação.
    /// </summary>
    [Test]
    public async Task IBSCBS_SemGruposNovosNT009_NaoSerializaEValidaNoSchemaHomologacao()
    {
        var dps = MontarDpsIBSCBS();
        dps.GerarId();

        var xml = dps.GetXml();

        foreach (var tag in new[] { "tpNFSeDebito", "tpNFSeCredito", "indZFMALC", "indDoacao", "gIBSCBSAjuste",
                     "gEstornoCred", "gPagAntecipado", "gPgtoVinc", "gIBSCBS" })
            await Assert.That(xml).DoesNotContain(tag);

        var valido = XmlSchemaValidation.ValidarXml(XmlSemAssinatura(xml), CaminhoSchemaDps, out var erros, out _);
        await Assert.That(valido).IsTrue().Because(string.Join(" | ", erros));
    }

    /// <summary>
    /// Preenchidos, os campos da NT 009 saem na ordem do Anexo VI v1.04.02 e voltam na leitura. Basta um dos grupos
    /// novos para que gIBSCBS seja gerado.
    /// </summary>
    [Test]
    public async Task IBSCBS_ComGruposNovosNT009_SerializaNaOrdemDoLeiauteELe()
    {
        var chaveAntecipada = "3550308" + "2" + "2" + CnpjAlfanumericoPrestador + new string('7', 26);
        var dps = MontarDpsIBSCBS();
        dps.Informacoes.TipoNFSeDebito = RTCTpNFSeDebito.TransferenciaCreditoSucessao;
        var ibscbs = dps.Informacoes.IBSCBS!;
        ibscbs.IndicadorZFMALC = RTCIndZFMALC.Sim;
        ibscbs.TipoEnteGovernamental = RTCTpEnteGov.Municipio;
        ibscbs.IndicadorDoacao = RTCIndDoacao.Doacao;
        ibscbs.PagamentosVinculados =
        [
            new RTCInfoPgto
            {
                NumeroPagamento = 1,
                IdTransacao = "E1234567820261215ABCDEF",
                MeioPagamento = RTCTpMeioPgto.PixDinamico,
                CNPJRecebedor = "12.ABC.678/0001-99",
                CNPJBasePSP = "00000000"
            }
        ];
        var grupo = ibscbs.Valores.Tributos.GrupoIBSCBS;
        grupo.GrupoAjuste = new RTCInfoTributosAjuste { ValorIBS = 12.34m, ValorCBS = 56.78m };
        grupo.GrupoEstornoCredito = new RTCInfoTributosEstornoCred { ValorIBSEstorno = 1.10m, ValorCBSEstorno = 2.20m };
        grupo.PagamentoAntecipado = [chaveAntecipada];
        dps.GerarId();

        var xml = dps.GetXml();
        var documento = XElement.Parse(xml);

        var infDps = documento.Descendants().Single(e => e.Name.LocalName == "infDPS");
        var nomesInfDps = infDps.Elements().Select(e => e.Name.LocalName).ToList();
        await Assert.That(nomesInfDps.IndexOf("tpNFSeDebito")).IsEqualTo(nomesInfDps.IndexOf("finNFSe") + 1);
        await Assert.That(infDps.Elements().Single(e => e.Name.LocalName == "tpNFSeDebito").Value).IsEqualTo("05");

        var ibscbsXml = infDps.Elements().Single(e => e.Name.LocalName == "IBSCBS");
        await Assert.That(string.Join(",", ibscbsXml.Elements().Select(e => e.Name.LocalName)))
            .IsEqualTo("indFinal,cIndOp,indZFMALC,tpEnteGov,indDoacao,valores,gPgtoVinc");

        var gIbsCbs = ibscbsXml.Descendants().Single(e => e.Name.LocalName == "gIBSCBS");
        await Assert.That(string.Join(",", gIbsCbs.Elements().Select(e => e.Name.LocalName)))
            .IsEqualTo("gIBSCBSAjuste,gEstornoCred,gPagAntecipado");

        var pagAntecipado = gIbsCbs.Elements().Single(e => e.Name.LocalName == "gPagAntecipado");
        await Assert.That(pagAntecipado.Elements().Select(e => e.Name.LocalName + "=" + e.Value))
            .IsEquivalentTo(new[] { "refNFSe=" + chaveAntecipada });

        var pgtoVinc = ibscbsXml.Elements().Single(e => e.Name.LocalName == "gPgtoVinc");
        await Assert.That(pgtoVinc.Elements().Select(e => e.Name.LocalName)).IsEquivalentTo(new[] { "pgto" });
        var pgto = pgtoVinc.Elements().Single();
        await Assert.That(string.Join(",", pgto.Elements().Select(e => e.Name.LocalName)))
            .IsEqualTo("nPag,idTransacao,tpMeioPgto,CNPJReceb,CNPJBasePSP");
        await Assert.That(pgto.Elements().Single(e => e.Name.LocalName == "tpMeioPgto").Value).IsEqualTo("17");
        await Assert.That(pgto.Elements().Single(e => e.Name.LocalName == "CNPJReceb").Value).IsEqualTo(CnpjAlfanumericoPrestador);

        var lida = Dps.Load(xml).Informacoes;
        await Assert.That(lida.TipoNFSeDebito).IsEqualTo(RTCTpNFSeDebito.TransferenciaCreditoSucessao);
        await Assert.That(lida.IBSCBS!.IndicadorZFMALC).IsEqualTo(RTCIndZFMALC.Sim);
        await Assert.That(lida.IBSCBS.IndicadorDoacao).IsEqualTo(RTCIndDoacao.Doacao);
        var pagamento = lida.IBSCBS.PagamentosVinculados!.Single();
        await Assert.That(pagamento.NumeroPagamento).IsEqualTo(1);
        await Assert.That(pagamento.MeioPagamento).IsEqualTo(RTCTpMeioPgto.PixDinamico);
        await Assert.That(pagamento.CNPJBasePSP).IsEqualTo("00000000");
        var grupoLido = lida.IBSCBS.Valores.Tributos.GrupoIBSCBS;
        await Assert.That(grupoLido.GrupoAjuste!.ValorIBS).IsEqualTo(12.34m);
        await Assert.That(grupoLido.GrupoAjuste.ValorCBS).IsEqualTo(56.78m);
        await Assert.That(grupoLido.GrupoEstornoCredito!.ValorIBSEstorno).IsEqualTo(1.10m);
        await Assert.That(grupoLido.GrupoEstornoCredito.ValorCBSEstorno).IsEqualTo(2.20m);
        await Assert.That(grupoLido.PagamentoAntecipado!).IsEquivalentTo(new[] { chaveAntecipada });
    }

    /// <summary>
    /// Uma DPS de nota de ajuste (finNFSe 1 ou 2) e com os novos tipos de ajuste de base de cálculo (1, 3 e 4) é lida;
    /// antes esses valores derrubavam a leitura do enum.
    /// </summary>
    [Test]
    [Arguments("1", "01", "tpNFSeCredito", "1")]
    [Arguments("2", "06", "tpNFSeDebito", "3")]
    [Arguments("2", "04", "tpNFSeDebito", "4")]
    public async Task Leitura_ValoresNovosDeDominioNT009_LeEnums(string finNFSe, string tipoAjuste, string tagTipo, string tpAjusteBC)
    {
        var dps = MontarDps();
        dps.Informacoes.IBSCBS = new RTCInfoIBSCBS
        {
            IndicadorUsoFinal = RTCIndFinal.Nao,
            CodigoIndicadorOperacao = "100301",
            Valores = new RTCInfoValoresIBSCBS
            {
                Tributos = new RTCInfoTributosIBSCBS { CodigoSituacaoTributaria = "000", CodigoClassificacaoTributaria = "000001" }
            }
        };
        dps.Informacoes.Valores.ValoresAjusteBC = new ValoresAjusteBC
        {
            Documentos =
            [
                new DocumentoAjusteBC
                {
                    TipoAjusteBC = RTCTpAjusteBC.Materiais,
                    ValorTotalDocumento = 150.00m,
                    ValorAjusteAplicado = 100.00m,
                    DataEmissaoDocumento = DateTime.Today,
                    DocumentoOutro = new RTCListaDocOutro { NumeroDocumento = "1", DescricaoDocumento = "Recibo" }
                }
            ]
        };
        dps.GerarId();

        var documento = XElement.Parse(dps.GetXml());
        var ns = documento.Name.Namespace;
        var finalidade = documento.Descendants(ns + "finNFSe").Single();
        finalidade.Value = finNFSe;
        finalidade.AddAfterSelf(new XElement(ns + tagTipo, tipoAjuste));
        documento.Descendants(ns + "tpAjusteBC").Single().Value = tpAjusteBC;

        var lida = Dps.Load(documento.ToString()).Informacoes;

        await Assert.That(lida.FinalidadeNFSe).IsEqualTo(finNFSe == "1" ? RTCFinNFSe.Credito : RTCFinNFSe.Debito);
        if (tagTipo == "tpNFSeCredito")
            await Assert.That(lida.TipoNFSeCredito).IsEqualTo(RTCTpNFSeCredito.MultaJuros);
        else
            await Assert.That(lida.TipoNFSeDebito).IsEqualTo(tipoAjuste == "06" ? RTCTpNFSeDebito.PagamentoAntecipado : RTCTpNFSeDebito.MultaJuros);

        var esperado = tpAjusteBC switch
        {
            "1" => RTCTpAjusteBC.AlimentacaoBebidasFrigobar,
            "3" => RTCTpAjusteBC.ProducaoExterna,
            _ => RTCTpAjusteBC.ReembolsoDespesas
        };
        await Assert.That(lida.Valores.ValoresAjusteBC!.Documentos!.Single().TipoAjusteBC).IsEqualTo(esperado);
    }

    private static Dps MontarDpsIBSCBS()
    {
        var dps = MontarDps();
        dps.Informacoes.IBSCBS = new RTCInfoIBSCBS
        {
            IndicadorUsoFinal = RTCIndFinal.Nao,
            CodigoIndicadorOperacao = "100301",
            Valores = new RTCInfoValoresIBSCBS
            {
                Tributos = new RTCInfoTributosIBSCBS
                {
                    CodigoSituacaoTributaria = "000",
                    CodigoClassificacaoTributaria = "000001"
                }
            }
        };
        return dps;
    }

    private static Dps MontarDpsOptanteSimples()
    {
        var dps = MontarDps();
        dps.Informacoes.Prestador.Regime = new RegimeTributario
        {
            OptanteSimplesNacional = OptanteSimplesNacional.OptanteMEEPP,
            RegimeApuracao = RegimeApuracao.TributosFederaisMunicipalSN,
            RegimeEspecial = RegimeEspecial.Nenhum
        };
        return dps;
    }

    [Test]
    public async Task IBSCBS_ComLocacaoImovel_UnidadesImobiliarias_EBensMoveis_ValidaNoSchemaHomologacao()
    {
        var dps = MontarDps();
        dps.Informacoes.IBSCBS = new RTCInfoIBSCBS
        {
            IndicadorUsoFinal = RTCIndFinal.Nao,
            CodigoIndicadorOperacao = "020101",
            IndicadorDestinatario = RTCIndDest.ProprioTomador,
            Imovel = new RTCInfoImovel
            {
                CodigoMunicipio = CodMunicipio,
                Locacao = new RTCLocacaoImovel
                {
                    PercentualCopropriedade = 100.00m,
                    ValorTotalOperacao = 2000.00m,
                    DataVencimentoOriginal = new DateTime(2026, 11, 10)
                },
                UnidadesImobiliarias = new()
                {
                    new RTCUnidadesImobiliarias
                    {
                        InscricaoImobiliariaFiscal = "INSC001",
                        Endereco = new EnderecoImovel
                        {
                            CEP = "01310100",
                            Logradouro = "Avenida Paulista",
                            Numero = "1000",
                            Bairro = "Bela Vista"
                        },
                        AjustesBCLocImoveis = new()
                        {
                            new RTCValoresBCImoveis
                            {
                                TipoAjusteBCLocImoveis = AjusteBCLocImoveis.TributosInclusosAluguel,
                                ValorAjusteBCLocImoveis = 50.00m
                            }
                        }
                    }
                }
            },
            BensMoveis = new()
            {
                new RTCInfoBensMoveis
                {
                    CodigoNCMBemMovel = "84713012",
                    DescricaoNCMBemMovel = "Notebook corporativo",
                    QuantidadeNCMBemMovel = 2
                }
            },
            Valores = new RTCInfoValoresIBSCBS
            {
                Tributos = new RTCInfoTributosIBSCBS
                {
                    CodigoSituacaoTributaria = "001",
                    CodigoClassificacaoTributaria = "000001"
                }
            }
        };
        dps.GerarId();

        var xml = dps.GetXml();

        var valido = XmlSchemaValidation.ValidarXml(XmlSemAssinatura(xml), CaminhoSchemaDps, out var erros, out _);
        await Assert.That(valido).IsTrue().Because(string.Join(" | ", erros));

        var lida = Dps.ReadFromXml(XElement.Parse(xml));
        var imovel = lida?.Informacoes.IBSCBS?.Imovel;
        await Assert.That(imovel).IsNotNull();
        await Assert.That(imovel!.CodigoMunicipio).IsEqualTo(CodMunicipio);
        await Assert.That(imovel.Locacao).IsNotNull();
        await Assert.That(imovel.Locacao!.PercentualCopropriedade).IsEqualTo(100.00m);
        await Assert.That(imovel.UnidadesImobiliarias).IsNotNull();
        await Assert.That(imovel.UnidadesImobiliarias!.Count).IsEqualTo(1);
        await Assert.That(imovel.UnidadesImobiliarias[0].InscricaoImobiliariaFiscal).IsEqualTo("INSC001");
        await Assert.That(imovel.UnidadesImobiliarias[0].AjustesBCLocImoveis!.Count).IsEqualTo(1);
        await Assert.That(lida!.Informacoes.IBSCBS!.BensMoveis!.Count).IsEqualTo(1);
        await Assert.That(lida.Informacoes.IBSCBS.BensMoveis[0].CodigoNCMBemMovel).IsEqualTo("84713012");
    }

    [Test]
    public async Task OperacaoCondominial_SerializaNaOrdemEValidaNoSchemaHomologacao()
    {
        var dps = MontarDpsCondominial();
        dps.Informacoes.IBSCBS!.Condominios = new RTCInfoCondominios
        {
            DataVencimentoOriginal = new DateTime(2026, 12, 10),
            Cobrancas = new()
            {
                new RTCCobrancaCondominio
                {
                    TipoCobranca = RTCTpCobranca.CondominioOrdinario,
                    ValorCobranca = 100.25m,
                    Detalhamentos = new()
                    {
                        new RTCDetalhamentoCobrancaCondominio
                        {
                            TipoDetalhamento = RTCTpDetCobranca.CondominioComumFixo,
                            ValorDetalhamento = 100.25m
                        }
                    }
                },
                new RTCCobrancaCondominio
                {
                    TipoCobranca = RTCTpCobranca.OutraCobranca,
                    DescricaoTipoCobranca = "Rateio extraordinário",
                    ValorCobranca = 25.75m,
                    Detalhamentos = new()
                    {
                        new RTCDetalhamentoCobrancaCondominio
                        {
                            TipoDetalhamento = RTCTpDetCobranca.Outro,
                            DescricaoTipoDetalhamento = "Reparo na área comum",
                            ValorDetalhamento = 25.75m
                        }
                    }
                }
            },
            Descontos = new()
            {
                new RTCDescontoCondominio
                {
                    TipoDesconto = RTCTpDesconto.Incondicionado,
                    ValorDesconto = 10.50m,
                    DescricaoTipoDesconto = "Desconto no rateio"
                }
            }
        };

        var xml = XmlSemAssinatura(dps.GetXml());
        var valido = XmlSchemaValidation.ValidarXml(xml, CaminhoSchemaDps, out var erros, out _);
        await Assert.That(valido).IsTrue().Because(string.Join(" | ", erros));

        var documento = XElement.Parse(xml);
        var grupo = documento.Descendants(documento.Name.Namespace + "condominios").Single();
        await Assert.That(XNode.DeepEquals(grupo, XmlCondominios(documento.Name.Namespace))).IsTrue();

        dps.Informacoes.TipoAmbiente = DFeTipoAmbiente.Producao;
        await Assert.That(dps.GetXml()).DoesNotContain("<condominios>");
    }

    [Test]
    public async Task OperacaoCondominial_LeCobrancasDetalhamentosEDescontosDoXml()
    {
        var documento = XElement.Parse(MontarDpsCondominial().GetXml());
        var ns = documento.Name.Namespace;
        documento.Descendants(ns + "IBSCBS").Single().Element(ns + "valores")!
            .AddBeforeSelf(XmlCondominios(ns));

        var grupo = Dps.Load(documento.ToString()).Informacoes.IBSCBS?.Condominios;
        await Assert.That(grupo).IsNotNull();
        await Assert.That(grupo!.DataVencimentoOriginal).IsEqualTo(new DateTime(2026, 12, 10));
        await Assert.That(grupo.Cobrancas.Count).IsEqualTo(2);

        var ordinaria = grupo.Cobrancas[0];
        await Assert.That(ordinaria.TipoCobranca).IsEqualTo(RTCTpCobranca.CondominioOrdinario);
        await Assert.That(ordinaria.ValorCobranca).IsEqualTo(100.25m);
        await Assert.That(ordinaria.Detalhamentos.Single().TipoDetalhamento).IsEqualTo(RTCTpDetCobranca.CondominioComumFixo);
        await Assert.That(ordinaria.Detalhamentos.Single().ValorDetalhamento).IsEqualTo(100.25m);

        var outra = grupo.Cobrancas[1];
        await Assert.That(outra.TipoCobranca).IsEqualTo(RTCTpCobranca.OutraCobranca);
        await Assert.That(outra.DescricaoTipoCobranca).IsEqualTo("Rateio extraordinário");
        await Assert.That(outra.ValorCobranca).IsEqualTo(25.75m);
        var detalhe = outra.Detalhamentos.Single();
        await Assert.That(detalhe.TipoDetalhamento).IsEqualTo(RTCTpDetCobranca.Outro);
        await Assert.That(detalhe.DescricaoTipoDetalhamento).IsEqualTo("Reparo na área comum");
        await Assert.That(detalhe.ValorDetalhamento).IsEqualTo(25.75m);

        var desconto = grupo.Descontos.Single();
        await Assert.That(desconto.TipoDesconto).IsEqualTo(RTCTpDesconto.Incondicionado);
        await Assert.That(desconto.ValorDesconto).IsEqualTo(10.50m);
        await Assert.That(desconto.DescricaoTipoDesconto).IsEqualTo("Desconto no rateio");
    }

    private static XElement XmlCondominios(XNamespace ns) => XElement.Parse($"""
        <grupo xmlns="{ns}">
          <condominios>
            <dVencOrig>2026-12-10</dVencOrig>
            <gCobranca>
              <tpCobranca>01</tpCobranca>
              <vCobranca>100.25</vCobranca>
              <gDetCobranca>
                <tpDetCobranca>003</tpDetCobranca>
                <vDetCobranca>100.25</vDetCobranca>
              </gDetCobranca>
            </gCobranca>
            <gCobranca>
              <tpCobranca>99</tpCobranca>
              <xTpCobranca>Rateio extraordinário</xTpCobranca>
              <vCobranca>25.75</vCobranca>
              <gDetCobranca>
                <tpDetCobranca>999</tpDetCobranca>
                <xTpDetCobranca>Reparo na área comum</xTpDetCobranca>
                <vDetCobranca>25.75</vDetCobranca>
              </gDetCobranca>
            </gCobranca>
            <gDesconto>
              <tpDesconto>1</tpDesconto>
              <vDesconto>10.50</vDesconto>
              <xTpDesconto>Desconto no rateio</xTpDesconto>
            </gDesconto>
          </condominios>
        </grupo>
        """).Element(ns + "condominios")!;

    private static Dps MontarDpsCondominial()
    {
        var dps = MontarDps();
        dps.Informacoes.Servico.Informacoes.CodTributacaoNacional = "990501";
        dps.Informacoes.Servico.Informacoes.Descricao = "Rateio condominial";
        dps.Informacoes.Valores.ValoresServico.Valor = 126.00m;
        dps.Informacoes.Valores.ValoresDesconto = new ValoresDesconto { ValorIncodicional = 10.50m };
        dps.Informacoes.Valores.Tributos.Municipal.ISSQN = TributoISSQN.NaoIncidencia;
        dps.Informacoes.IBSCBS = new RTCInfoIBSCBS
        {
            IndicadorDestinatario = RTCIndDest.ProprioTomador,
            Valores = new RTCInfoValoresIBSCBS
            {
                Tributos = new RTCInfoTributosIBSCBS
                {
                    CodigoSituacaoTributaria = "001",
                    CodigoClassificacaoTributaria = "000001"
                }
            }
        };
        dps.GerarId();
        return dps;
    }

    [Test]
    public async Task Release2_DpsSemIBSCBS_ValidaComIndDestNaRaiz()
    {
        var dps = MontarDps();
        dps.Informacoes.DhEmissao = new DateTimeOffset(2026, 11, 24, 0, 0, 0, TimeSpan.FromHours(-3));
        dps.GerarId();

        var xml = XmlSemAssinatura(dps.GetXml());
        var informacoes = XElement.Parse(xml).Elements().Single();
        var campos = informacoes.Elements().Select(c => c.Name.LocalName).ToArray();
        await Assert.That(campos[Array.IndexOf(campos, "toma") + 1]).IsEqualTo("indDest");
        await Assert.That(xml).Contains("<indDest>0</indDest>");
        var valido = XmlSchemaValidation.ValidarXml(xml, CaminhoSchemaDps, out var erros, out _);
        await Assert.That(valido).IsTrue().Because(string.Join(" | ", erros));
    }

    [Test]
    public async Task Release2_ImportacaoDoTomador_ValidaELeComercioExterior()
    {
        var dps = MontarDps();
        var inf = dps.Informacoes;
        inf.DhEmissao = new DateTimeOffset(2026, 11, 24, 12, 0, 0, TimeSpan.FromHours(-3));
        inf.TipoEmitente = EmitenteDps.Tomador;
        inf.MotivoEmissao = MotivoEmissaoTomadoIntermediario.ImportacaoServico;
        inf.Prestador.CNPJ = null;
        inf.Prestador.Nif = "FORNECEDOR01";
        inf.Servico.ServicoExterior = new ServicoExterior
        {
            Modo = ModoPrestacao.ConsumoBrasilExterior,
            CodMoeda = 840,
            ValorServico = 10m,
            NumeroDeclaracaoImportacao = "123",
            NumeroDuimp = "26BR00012345678",
            NumeroFatura = "0012",
            ValorFatura = 100m,
            NumeroContratoCambio = "0123"
        };
        inf.Valores.ValoresAjusteBC = new ValoresAjusteBC
        {
            ValorAjusteBCIBSCBSComercioExterior = -0.25m
        };
        dps.GerarId();
        var xml = XmlSemAssinatura(dps.GetXml());

        await Assert.That(inf.Id.Substring(11, 14)).IsEqualTo(CnpjAlfanumericoTomador);
        await Assert.That(xml).Contains("<cMotivoEmisTI>1</cMotivoEmisTI>");
        await Assert.That(xml).Contains("<mdPrestacao>5</mdPrestacao>");
        await Assert.That(xml).DoesNotContain("<vServMoeda>");
        await Assert.That(xml).DoesNotContain("<nDI>");
        var valido = XmlSchemaValidation.ValidarXml(xml, CaminhoSchemaDps, out var erros, out _);
        await Assert.That(valido).IsTrue().Because(string.Join(" | ", erros));

        var recarregada = Dps.Load(xml).Informacoes;
        await Assert.That(recarregada.Servico.ServicoExterior!.NumeroDuimp).IsEqualTo("26BR00012345678");
        await Assert.That(recarregada.Servico.ServicoExterior.NumeroFatura).IsEqualTo("0012");
        await Assert.That(recarregada.Valores.ValoresAjusteBC!.ValorAjusteBCIBSCBSComercioExterior).IsEqualTo(-0.25m);
    }

    [Test]
    public async Task Release2_GerarId_UsaCpfDoIntermediario()
    {
        var dps = MontarDps();
        dps.Informacoes.TipoEmitente = EmitenteDps.Intermediário;
        dps.Informacoes.Intermediario = new InfoPessoaNFSe { CPF = "12345678909" };
        dps.GerarId();

        await Assert.That(dps.Informacoes.Id.Substring(10, 15)).IsEqualTo("100012345678909");
    }

    [Test]
    public async Task Release2_Evento_EscreveMunicipioEValidaContraXsd()
    {
        var dps = MontarDps();
        dps.Informacoes.DhEmissao = new DateTimeOffset(2026, 11, 24, 12, 0, 0, TimeSpan.FromHours(-3));
        dps.Informacoes.Servico.Informacoes.CodTributacaoNacional = "171001";
        dps.Informacoes.Servico.Evento = new EventoServicoNFSe
        {
            Descricao = "Evento de teste",
            CodigoMunicipio = "3304557",
            IdEvento = "EVENTO001",
            DataInicio = new DateTime(2026, 11, 24),
            DataFim = new DateTime(2026, 11, 25)
        };
        dps.GerarId();
        var xml = XmlSemAssinatura(dps.GetXml());

        var valido = XmlSchemaValidation.ValidarXml(xml, CaminhoSchemaDps, out var erros, out _);
        await Assert.That(valido).IsTrue().Because(string.Join(" | ", erros));
        await Assert.That(Dps.Load(xml).Informacoes.Servico.Evento!.CodigoMunicipio).IsEqualTo("3304557");
    }

    /// <summary>
    /// Monta uma DPS v1.01 mínima e completa o suficiente para passar no schema.
    /// </summary>
    private static string XmlSemAssinatura(string xml)
    {
        // As amostras são não assinadas. TCDPS permite omitir ds:Signature, mas não uma assinatura vazia.
        var documento = XElement.Parse(xml);
        documento.Elements(XName.Get("Signature", "http://www.w3.org/2000/09/xmldsig#")).Remove();
        return documento.ToString();
    }

    private static Dps MontarDps() => new()
    {
        Versao = VersaoNFSe.Ve101,
        Informacoes = new InfDps
        {
            TipoAmbiente = DFeTipoAmbiente.Homologacao,
            DhEmissao = new DateTimeOffset(2026, 11, 23, 12, 0, 0, TimeSpan.FromHours(-3)),
            LocalidadeEmitente = CodMunicipio,
            Serie = "13",
            NumeroDps = "7",
            Competencia = new DateTime(2026, 11, 23),
            TipoEmitente = EmitenteDps.Prestador,
            Prestador = new PrestadorDps
            {
                CNPJ = CnpjAlfanumericoPrestador,
                Email = "prestador@teste.com",
                Regime = new RegimeTributario
                {
                    OptanteSimplesNacional = OptanteSimplesNacional.NaoOptante,
                    RegimeEspecial = RegimeEspecial.Nenhum
                }
            },
            Tomador = new InfoPessoaNFSe
            {
                CNPJ = CnpjAlfanumericoTomador,
                Nome = "Tomador de Teste Ltda",
                Endereco = new EnderecoNFSe
                {
                    Logradouro = "Avenida Paulista",
                    Numero = "1000",
                    Bairro = "Bela Vista",
                    Municipio = new MunicipioNacional
                    {
                        CEP = "01310100",
                        CodMunicipio = CodMunicipio
                    }
                }
            },
            Servico = new ServicoNFSe
            {
                Localidade = new LocalidadeNFSe
                {
                    CodMunicipioPrestacao = CodMunicipio
                },
                Informacoes = new InformacoesServico
                {
                    CodTributacaoNacional = "010101",
                    CodTributacaoMunicipio = "002",
                    Descricao = "Servico de desenvolvimento de software"
                }
            },
            Valores = new ValoresDps
            {
                ValoresServico = new ValoresServico { Valor = 100 },
                Tributos = new TributosNFSe
                {
                    Municipal = new TributoMunicipal
                    {
                        ISSQN = TributoISSQN.OperacaoTributavel,
                        TipoRetencaoISSQN = TipoRetencaoISSQN.NaoRetido
                    },
                    Total = new TotalTributos
                    {
                        PorcentagemTotal = new PorcentagemTotalTributos
                        {
                            TotalEstadual = 0,
                            TotalFederal = 0,
                            TotalMunicipal = 0
                        }
                    }
                }
            },
            IBSCBS = null
        }
    };
}
