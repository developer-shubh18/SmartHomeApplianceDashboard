using ApplianceDashboard.Models;

namespace ApplianceDashboard.Repositories;

/// <summary>
/// Abstraction over data access — enables swapping ADO.NET, EF Core, or mocks.
/// Follows the Dependency Inversion Principle (OOP / SOLID).
/// </summary>
public interface IApplianceRepository
{
    IEnumerable<Appliance> GetAll();
    Appliance? GetById(int id);
    int Add(Appliance appliance);
    void Update(Appliance appliance);
    void Delete(int id);
    void Toggle(int id);
    IEnumerable<string> GetRooms();
}
