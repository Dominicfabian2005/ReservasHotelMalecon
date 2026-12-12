using Hotel.Entidades;

namespace ProyectoReservashotel.UI;

/// <summary>Base de todos los formularios: tema, escalado por DPI y manejo de errores en un solo sitio.</summary>
internal class FormBase : Form
{
    public FormBase()
    {
        // Las letras ya crecen solas con la escala de Windows; las medidas en píxeles
        // se escalan a mano una sola vez, justo antes de mostrar el formulario.
        AutoScaleMode = AutoScaleMode.None;
        Font = Tema.Texto;
        BackColor = Tema.Arena;
        ForeColor = Tema.Tinta;
        DoubleBuffered = true;
    }

    private bool _escalado;

    protected override void OnLoad(EventArgs e)
    {
        if (!_escalado && Math.Abs(Tema.Factor - 1f) > 0.01f)
        {
            _escalado = true;
            var minimo = MinimumSize;
            Scale(new SizeF(Tema.Factor, Tema.Factor));
            if (minimo != Size.Empty) MinimumSize = new Size(Tema.E(minimo.Width), Tema.E(minimo.Height));
            if (TopLevel && StartPosition == FormStartPosition.CenterScreen) CenterToScreen();
        }
        base.OnLoad(e);
    }

    /// <summary>Ejecuta una acción y traduce cualquier excepción a un mensaje entendible.</summary>
    protected bool Intentar(Action accion, Nota? nota = null)
    {
        try
        {
            accion();
            return true;
        }
        catch (Exception ex)
        {
            MostrarError(ex, nota);
            return false;
        }
    }

    protected async Task<bool> IntentarAsync(Func<Task> accion, Nota? nota = null)
    {
        UseWaitCursor = true;
        try
        {
            await accion();
            return true;
        }
        catch (Exception ex)
        {
            MostrarError(ex, nota);
            return false;
        }
        finally
        {
            UseWaitCursor = false;
        }
    }

    private void MostrarError(Exception ex, Nota? nota)
    {
        if (ex is ReglaNegocioException)
        {
            if (nota != null) nota.Problema(ex.Message);
            else MessageBox.Show(this, ex.Message, "Revisa los datos", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        string texto = ex.GetType().Name == "SqlException" || ex is FileNotFoundException
            ? "No se pudo conectar con la base de datos.\n\nRevisa que SQL Server esté encendido y que la cadena de conexión de appsettings.json sea la correcta.\n\nDetalle: " + ex.Message
            : "Ocurrió un error inesperado.\n\nDetalle: " + ex.Message;
        MessageBox.Show(this, texto, "Hotel Casa Malecón", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    protected bool Confirmar(string pregunta, string titulo = "Confirmar") =>
        MessageBox.Show(this, pregunta, titulo, MessageBoxButtons.YesNo, MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button2) == DialogResult.Yes;

    /// <summary>Coloca controles uno debajo del otro según su altura real. Devuelve la siguiente Y libre.</summary>
    protected static int Apilar(Control padre, int x, int y, int separacion, params Control[] controles)
    {
        foreach (var c in controles)
        {
            c.Location = new Point(x, y);
            if (c.Parent != padre) padre.Controls.Add(c);
            y += c.Height + separacion;
        }
        return y;
    }

    protected static Label Rotulo(string texto, Font fuente, Color color, int x, int y, bool auto = true) => new()
    {
        Text = texto,
        Font = fuente,
        ForeColor = color,
        AutoSize = auto,
        Location = new Point(x, y),
        BackColor = Color.Transparent
    };
}

/// <summary>Pantallas que se muestran dentro de FrmPrincipal.</summary>
internal class PantallaBase : FormBase
{
    protected readonly Nota Nota = new();

    public PantallaBase()
    {
        TopLevel = false;
        FormBorderStyle = FormBorderStyle.None;
        Dock = DockStyle.Fill;
        Padding = new Padding(28, 8, 28, 24);
    }

    /// <summary>Título que FrmPrincipal pone en la barra superior.</summary>
    public virtual string Titulo => "";
    public virtual string Bajada => "";
}
