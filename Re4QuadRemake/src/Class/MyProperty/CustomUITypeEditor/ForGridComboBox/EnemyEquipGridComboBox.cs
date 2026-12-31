using System.ComponentModel;
using System.Linq;

namespace Re4QuadExtremeEditor.src.Class.MyProperty.CustomUITypeEditor
{
    /// <summary>An ESL enemy, or the enemy stored in an ITA snake.</summary>
    public interface IEnemyEquipment
    {
        ushort EquipmentEnemy { get; }
        /// <param name="offset">5, 6 or 7, like in the ESL.</param>
        byte GetEquipByte(int offset);
    }

    /// <summary>Drop-down of the ESL equipment bytes; the list depends on the selected enemy.</summary>
    public abstract class EnemyEquipGridComboBox : GridComboBox
    {
        protected abstract int Offset { get; }

        protected override bool RefreshDataListEveryTime { get { return true; } }

        protected override void RetrieveDataList(ITypeDescriptorContext context)
        {
            var prop = context != null ? context.Instance as IEnemyEquipment : null;
            if (prop == null) { DataList = new ByteObjForListBox[0]; return; }

            var list = EmEquip.Options(prop.EquipmentEnemy, Offset)
                .Select(o => new ByteObjForListBox(o.Key, o.Value)).ToList();
            byte current = prop.GetEquipByte(Offset);
            if (!list.Any(o => o.ID == current)) list.Add(new ByteObjForListBox(current, current.ToString("X2") + " : Other"));
            DataList = list.ToArray();
        }

        protected override object GetDataObjectSelected(ITypeDescriptorContext context)
        {
            return SelectedDataObject;
        }

        protected override void onStart()
        {
        }
    }

    public class EnemyEquip1GridComboBox : EnemyEquipGridComboBox { protected override int Offset { get { return 5; } } }
    public class EnemyEquip2GridComboBox : EnemyEquipGridComboBox { protected override int Offset { get { return 6; } } }
    public class EnemyWeaponGridComboBox : EnemyEquipGridComboBox { protected override int Offset { get { return 7; } } }
}
