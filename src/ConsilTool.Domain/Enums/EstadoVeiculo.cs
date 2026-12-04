namespace ConsilTool.Domain.Enums;

/// <summary>Estado do veículo no ciclo staging → faturação. "Importado" = enviado para a faturação.</summary>
public enum EstadoVeiculo { PorValidar = 1, Validado = 2, ComErro = 3, Rejeitado = 4, Importado = 5 }

/// <summary>Resultado da comparação da marca/modelo com Tbl_Aut_Marcas e Tbl_Aut_Modelos.</summary>
public enum ComparacaoMarcaModelo { NaoExiste = 0, Parcial = 1, Existe = 2 }
