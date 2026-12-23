using System;
using System.Runtime.InteropServices;
using Combo;
using UnityEngine;

public class PlayerController
{
    public static Player GetPlayer()
    {
        var go = GameObject.FindGameObjectWithTag("Player");
        return go?.GetComponent<Player>();
    }

    public static GameObject SpawnPlayer(Role role)
    {
        // The Player survives scene changes. Keep one tagged object when choosing a new role.
        var playComp = GetPlayer();
        if (playComp == null)
        {
            Log.I("[Player] 创建常驻角色对象");
            playComp = GameObject.Instantiate(Resources.Load<GameObject>("Prefabs/Player")).GetComponent<Player>();
        }
        else Log.I("[Player] 切换常驻角色");
        playComp.CreateRole(role);
        Log.I("[Player] 本地角色已绑定");
        return playComp.gameObject;
    }

    public static void PlayerEnterGame(Player player) {
        player.EnterGame();
    }

    public static void PlayerLevelUpdate(Player player, int changeLevel) {
        player.UpDateLevel(changeLevel);
    }

    public static Role GetRoleInfo(Player player)
    {
        return player.role;
    }

    public static void UpdateRole(Player player, Role role)
    {
        player.UpdateRole(role);
    }

    public static void ClearInfo(Player player)
    {
        player.ClearInfo();
    }
    public static Role GetDefaultRole()
    {
        Role role = new Role();
        role.gender = 0;
        role.roleCreateTime = 0;
        role.roleId = "default";
        role.roleLevel = 1;
        role.roleName = "default";
        role.serverId = 1;
        role.serverName = "default";
        role.type = 0;
        role.zoneId = 1;
        return role;
    }
}
