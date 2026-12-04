"""
Extrai do docs/script.sql (UTF-16, ~1765 tabelas) só o esquema das tabelas relevantes para o chat de IA
e grava-o em ai-context/esquema-faturacao.txt (formato compacto, uma linha por tabela).
Uso:  python tools/gerar-esquema-ia.py
"""
import re
import sys
from pathlib import Path

RAIZ = Path(__file__).resolve().parent.parent
ORIGEM = RAIZ / "docs" / "script.sql"
DESTINO = RAIZ / "ai-context" / "esquema-faturacao.txt"

# Tabelas relevantes (veículos, marcas, modelos, tipos de processo, numeradores e processos)
TABELAS = ["Tbl_Aut_Viaturas", "Tbl_Aut_Marcas", "Tbl_Aut_Modelos", "Tbl_Aut_TiposProcessos", "Tbl_Numeradores", "Mov_Std_Processos"]

texto = ORIGEM.read_text(encoding="utf-16")
saida = [
    "# Esquema (extraído de docs/script.sql) das tabelas relevantes da base de dados de faturação Emp_WEB.",
    "# Formato: coluna:tipo (* = obrigatória). Serve só para a IA perceber o significado dos campos;",
    "# os dados só se obtêm através das ferramentas de consulta disponíveis.",
    "",
]
for t in TABELAS:
    m = re.search(r"CREATE TABLE \[dbo\]\.\[" + re.escape(t) + r"\]\(\r?\n(.*?)\r?\n(?: CONSTRAINT|\) ON \[)", texto, flags=re.S)
    if not m:
        sys.exit(f"Tabela não encontrada no script: {t}")
    colunas = []
    for linha in m.group(1).splitlines():
        c = re.match(r"\s*\[(\w+)\]\s+\[(?:dbo\]\.\[)?(\w+)\](\(\w+(?:,\s*\d+)?\))?\s*(?:IDENTITY\([^)]*\)\s*)?(NOT NULL|NULL)?", linha)
        if c:
            nome, tipo, tam, nulo = c.groups()
            colunas.append(f"{nome}:{tipo}{tam or ''}{'*' if nulo == 'NOT NULL' else ''}")
    saida.append(f"{t}({', '.join(colunas)})")
    saida.append("")

DESTINO.parent.mkdir(exist_ok=True)
DESTINO.write_text("\n".join(saida), encoding="utf-8")
print(f"{DESTINO} gerado: {len(TABELAS)} tabelas, {DESTINO.stat().st_size} bytes")
