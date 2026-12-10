using Xunit;

// Cada fixture crea una base de datos propia y configura variables de entorno de
// proceso (cadena de conexión y seed). Si se ejecutan en paralelo, un fixture
// sobrescribe la configuración del otro.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
