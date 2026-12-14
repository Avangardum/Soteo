using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Soteo.Core.Entities;
using Soteo.Core.Entities.Units;

namespace Soteo.Core.Tests.Helpers;

public abstract class UnitTestBase
{
    protected TestUnit Sut { get; }
    protected IEntityManager EntityManager { get; }
    protected IUnitNode Node { get; }
    protected IServiceProvider ServiceProvider { get; }

    public UnitTestBase()
    {
        EntityManager = Substitute.For<IEntityManager>();
        Node = Substitute.For<IUnitNode>();
        ServiceProvider = new ServiceCollection().AddSingleton(EntityManager).BuildServiceProvider();
        var inventory = new Inventory(8);
        var equipmentInventory =
            new EquipmentInventory(EquipmentSlot.MainHand ,EquipmentSlot.Head, EquipmentSlot.Potion);
        Guid id = Guid.NewGuid();
        Sut = new TestUnit
        (
            id,
            id,
            Node,
            inventory,
            equipmentInventory
        );
    }
}
