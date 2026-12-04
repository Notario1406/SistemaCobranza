using System.Windows;
using System.Windows.Controls;
using Cobranza.Escritorio.ViewModels;

namespace Cobranza.Escritorio.Vistas;

// Código de las vistas. La lógica está en los ViewModels; acá solo InitializeComponent
// y lo que WPF obliga a resolver en la vista.

public partial class CobrosView : UserControl
{
    public CobrosView() => InitializeComponent();
}

public partial class ClientesView : UserControl
{
    public ClientesView() => InitializeComponent();
}

public partial class FichaClienteView : UserControl
{
    public FichaClienteView() => InitializeComponent();
}

public partial class FacturasView : UserControl
{
    public FacturasView() => InitializeComponent();
}

public partial class PagosView : UserControl
{
    public PagosView() => InitializeComponent();
}

public partial class PromesasView : UserControl
{
    public PromesasView() => InitializeComponent();
}

public partial class CajaView : UserControl
{
    public CajaView() => InitializeComponent();
}

public partial class UsuariosView : UserControl
{
    public UsuariosView() => InitializeComponent();
}

public partial class ConfiguracionView : UserControl
{
    public ConfiguracionView() => InitializeComponent();
}

public partial class ReportesView : UserControl
{
    public ReportesView() => InitializeComponent();

    /// <summary>Las columnas del reporte se generan solas; las de montos se alinean a la derecha.</summary>
    private void Tabla_AutoGeneratingColumn(object? sender, DataGridAutoGeneratingColumnEventArgs e)
    {
        if (DataContext is ReportesViewModel vm && vm.ColumnasMonto.Contains(e.PropertyName) && e.Column is DataGridTextColumn columna)
            columna.ElementStyle = (Style)FindResource("CeldaMonto");
        if (DataContext is ReportesViewModel { Tabla: { } tabla })
            e.Column.Header = tabla.Table!.Columns[e.PropertyName]!.Caption;
        e.Column.Width = new DataGridLength(1, DataGridLengthUnitType.Star);
    }
}

public partial class AuditoriaView : UserControl
{
    public AuditoriaView() => InitializeComponent();
}
