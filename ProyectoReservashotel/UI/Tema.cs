using System.Drawing.Text;
using Hotel.Entidades;

namespace ProyectoReservashotel.UI;

/// <summary>
/// Colores y letras del sistema. Verde bosque y arena, con terracota para las acciones:
/// los tonos de las fachadas de la Zona Colonial.
/// </summary>
internal static class Tema
{
    public static readonly Color Bosque = Color.FromArgb(31, 58, 51);
    public static readonly Color BosqueHover = Color.FromArgb(43, 75, 66);
    public static readonly Color BosqueTexto = Color.FromArgb(201, 214, 205);
    public static readonly Color Arena = Color.FromArgb(244, 239, 230);
    public static readonly Color Papel = Color.FromArgb(255, 253, 248);
    public static readonly Color Linea = Color.FromArgb(226, 216, 200);
    public static readonly Color Tinta = Color.FromArgb(43, 38, 33);
    public static readonly Color TintaSuave = Color.FromArgb(122, 111, 98);
    public static readonly Color Terracota = Color.FromArgb(181, 86, 47);
    public static readonly Color TerracotaOscura = Color.FromArgb(150, 68, 35);
    public static readonly Color Ocre = Color.FromArgb(201, 161, 91);
    public static readonly Color Verde = Color.FromArgb(47, 93, 80);
    public static readonly Color VerdeFondo = Color.FromArgb(226, 237, 229);
    public static readonly Color Rojo = Color.FromArgb(155, 59, 46);
    public static readonly Color RojoFondo = Color.FromArgb(246, 225, 219);
    public static readonly Color Gris = Color.FromArgb(108, 116, 120);
    public static readonly Color FilaAlterna = Color.FromArgb(250, 246, 239);
    public static readonly Color Seleccion = Color.FromArgb(238, 226, 207);

    /// <summary>Escala de Windows (1 = 100 %, 1.5 = 150 %). Las medidas del código están pensadas a 100 %.</summary>
    public static readonly float Factor = LeerFactor();

    public static int E(int pixeles) => (int)Math.Round(pixeles * Factor);

    private static float LeerFactor()
    {
        using var g = Graphics.FromHwnd(IntPtr.Zero);
        return g.DpiX / 96f;
    }

    public static readonly Font Texto = new("Segoe UI", 9.75f);
    public static readonly Font TextoFuerte = new("Segoe UI Semibold", 9.75f);
    public static readonly Font Pequena = new("Segoe UI", 8.25f);
    public static readonly Font Etiqueta = new("Segoe UI Semibold", 8.25f);
    public static readonly Font Titulo = new("Georgia", 20f);
    public static readonly Font Subtitulo = new("Georgia", 13f);
    public static readonly Font Numero = new("Georgia", 22f);
    public static readonly Font Iconos = new(FuenteIconos(), 12f);

    // Glifos de Segoe Fluent Icons / MDL2
    public const string IcoInicio = "";
    public const string IcoReservas = "";
    public const string IcoServicios = "";
    public const string IcoUsuarios = "";
    public const string IcoReportes = "";
    public const string IcoSalir = "";

    private static string FuenteIconos()
    {
        using var fuentes = new InstalledFontCollection();
        return fuentes.Families.Any(f => f.Name == "Segoe Fluent Icons") ? "Segoe Fluent Icons" : "Segoe MDL2 Assets";
    }

    public static Color ColorEstado(string estado) => estado switch
    {
        EstadosReserva.Confirmada => Verde,
        EstadosReserva.Cancelada => Rojo,
        _ => Gris
    };

    public static void EstilizarGrid(DataGridView g)
    {
        g.AutoGenerateColumns = false;
        g.ReadOnly = true;
        g.AllowUserToAddRows = false;
        g.AllowUserToDeleteRows = false;
        g.AllowUserToResizeRows = false;
        g.MultiSelect = false;
        g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        g.RowHeadersVisible = false;
        g.BorderStyle = BorderStyle.None;
        g.BackgroundColor = Papel;
        g.GridColor = Linea;
        g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        g.EnableHeadersVisualStyles = false;
        g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        g.ColumnHeadersHeight = E(38);
        g.RowTemplate.Height = E(36);
        g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        g.Font = Texto;

        g.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Papel,
            ForeColor = TintaSuave,
            Font = Etiqueta,
            SelectionBackColor = Papel,
            SelectionForeColor = TintaSuave,
            Padding = new Padding(8, 0, 0, 0),
            Alignment = DataGridViewContentAlignment.MiddleLeft
        };
        g.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Papel,
            ForeColor = Tinta,
            SelectionBackColor = Seleccion,
            SelectionForeColor = Tinta,
            Padding = new Padding(8, 0, 0, 0)
        };
        g.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle { BackColor = FilaAlterna };
    }

    public static DataGridViewTextBoxColumn Columna(string titulo, string propiedad, int peso = 100, string? formato = null)
    {
        var c = new DataGridViewTextBoxColumn
        {
            HeaderText = titulo,
            DataPropertyName = propiedad,
            FillWeight = peso,
            SortMode = DataGridViewColumnSortMode.NotSortable
        };
        if (formato != null)
        {
            c.DefaultCellStyle.Format = formato;
            c.DefaultCellStyle.FormatProvider = Formato.Cultura;
        }
        return c;
    }
}
