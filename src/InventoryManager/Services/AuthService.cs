using System;
using InventoryManager.Data;
using InventoryManager.Models;

namespace InventoryManager.Services
{
    public static class AuthService
    {
        public static UserAccount CurrentUser { get; private set; }

        public static bool IsAdmin
        {
            get { return CurrentUser != null && CurrentUser.Role == "管理员"; }
        }

        public static UserAccount Login(string userName, string password)
        {
            UserAccount user = UserRepository.Authenticate(userName, password);
            if (user != null)
            {
                CurrentUser = user;
                OperationLogRepository.Add(user.UserName, "登录", "登录成功");
            }
            return user;
        }

        public static void Logout()
        {
            if (CurrentUser != null)
            {
                OperationLogRepository.Add(CurrentUser.UserName, "退出", "退出系统");
                CurrentUser = null;
            }
        }

        public static void ChangePassword(string oldPassword, string newPassword)
        {
            if (CurrentUser == null)
            {
                throw new InvalidOperationException("请先登录。");
            }
            UserRepository.ChangePassword(CurrentUser.Id, oldPassword, newPassword);
            CurrentUser.MustChangePassword = false;
            OperationLogRepository.Add(CurrentUser.UserName, "修改密码", "修改本人密码");
        }

        public static void ChangePasswordAfterLogin(string newPassword)
        {
            if (CurrentUser == null)
            {
                throw new InvalidOperationException("请先登录。");
            }
            UserRepository.UpdatePassword(CurrentUser.Id, newPassword);
            CurrentUser.MustChangePassword = false;
            OperationLogRepository.Add(CurrentUser.UserName, "首次修改密码", "设置新密码");
        }

        public static string CurrentUserName
        {
            get { return CurrentUser == null ? "" : CurrentUser.UserName; }
        }
    }
}
