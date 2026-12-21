using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace AgriSense.Services;

public sealed class OtpService(AccessDb db, UserManager<IdentityUser> users,
    IDataProtectionProvider provider, ILogger<OtpService> log)
{
    const string Store="AgriSense";
    const string Slot="email-otp";
    readonly IDataProtector protector=provider.CreateProtector("AgriSense.EmailOtp.v1");
    static bool Test=>Environment.GetEnvironmentVariable("AGRISENSE_TEST")=="1";
    static string? Env(string key)=>Environment.GetEnvironmentVariable(key)
        ?? Environment.GetEnvironmentVariable(key,EnvironmentVariableTarget.User);
    public static bool Ready=>Test || (!string.IsNullOrWhiteSpace(Env("AGRISENSE_GMAIL")) &&
        (!string.IsNullOrWhiteSpace(Env("AGRISENSE_GMAIL_PROTECTED")) || !string.IsNullOrWhiteSpace(Env("AGRISENSE_GMAIL_APP_PASSWORD"))));
    public static bool Valid(string? email)=>InputValidation.Email(email);
    record Challenge(string Purpose,string Cipher,DateTime Sent,int Attempts,DateTime Blocked);
    async Task<Challenge?> Read(IdentityUser user)
    {
        var json=await users.GetAuthenticationTokenAsync(user,Store,Slot);
        return json==null?null:JsonSerializer.Deserialize<Challenge>(json);
    }
    async Task Save(IdentityUser user,Challenge challenge)
    {
        if(!(await users.SetAuthenticationTokenAsync(user,Store,Slot,JsonSerializer.Serialize(challenge))).Succeeded)
            throw new InvalidOperationException("OTP persistence failed");
    }
    static string Bind(IdentityUser u,string purpose,string code)=>$"{u.Id}|{u.SecurityStamp}|{u.NormalizedEmail}|{purpose}|{code}";
    static bool Eligible(IdentityUser? u,string purpose)=>u!=null && u.LockoutEnd!=DateTimeOffset.MaxValue &&
        (purpose=="register" && u.PasswordHash==null && !u.EmailConfirmed || purpose=="reset" && u.EmailConfirmed);

    public async Task<bool> Send(string email,string purpose)
    {
        if(!Valid(email)||!Ready)return false;
        string code;
        string recipient;
        await using(var tx=await db.Database.BeginTransactionAsync()){
            var user=await users.FindByEmailAsync(email);
            if(user==null && purpose=="register"){
                user=new IdentityUser(email){Email=email};
                if(!(await users.CreateAsync(user)).Succeeded)return false;
            }
            if(user==null||!Eligible(user,purpose))return false;
            recipient=user.Email!;
            var old=await Read(user);
            var now=DateTime.UtcNow;
            if(old!=null&&(old.Blocked>now||old.Sent.AddSeconds(60)>now))return false;
            code=RandomNumberGenerator.GetInt32(100000,1000000).ToString();
            await Save(user,new(purpose,protector.Protect(Bind(user,purpose,code)),now,
                old!=null && old.Sent.AddMinutes(15)>now && old.Blocked==default?old.Attempts:0,default));
            await tx.CommitAsync();
        }
        try{
            if(Test){
                await File.WriteAllTextAsync(Path.Combine(Access.Folder,"test-mail"),code);
                return true;
            }
            if(!OperatingSystem.IsWindows())throw new PlatformNotSupportedException();
            var sender=Env("AGRISENSE_GMAIL")!;
            var password=Env("AGRISENSE_GMAIL_APP_PASSWORD") ?? Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(Env("AGRISENSE_GMAIL_PROTECTED")!),null,DataProtectionScope.CurrentUser));
            var title=purpose=="reset"?"استعادة كلمة المرور | Password reset":"تأكيد البريد | Verify email";
            var message=new MimeMessage();
            message.From.Add(new MailboxAddress("AgriSense AI",sender));
            message.To.Add(MailboxAddress.Parse(recipient));
            message.Subject="AgriSense AI · "+title;
            message.Body=new TextPart("plain"){Text=$"{title}\n\n{code}\n\nصالح لمدة 10 دقائق. لا تشاركه مع أحد.\nValid for 10 minutes. Never share this code."};
            using var client=new SmtpClient();
            using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(20));
            await client.ConnectAsync("smtp.gmail.com",587,SecureSocketOptions.StartTls,timeout.Token);
            await client.AuthenticateAsync(sender,password,timeout.Token);
            await client.SendAsync(message,timeout.Token);
            await client.DisconnectAsync(true,timeout.Token);
        }catch(Exception ex){log.LogWarning("Mail delivery failed: {Type}",ex.GetType().Name);return false;}
        return true;
    }

    public async Task<bool> Finish(string email,string purpose,string code,string? password)
    {
        if(!Valid(email)||code is not {Length:6})return false;
        await using var tx=await db.Database.BeginTransactionAsync();
        var user=await users.FindByEmailAsync(email);
        if(user==null||!Eligible(user,purpose))return false;
        var c=await Read(user);
        var now=DateTime.UtcNow;
        if(c==null||c.Purpose!=purpose||c.Blocked>now||c.Sent.AddMinutes(10)<=now)return false;
        string bound;
        try{bound=protector.Unprotect(c.Cipher);}catch(CryptographicException){return false;}
        if(!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(bound),Encoding.UTF8.GetBytes(Bind(user,purpose,code)))){
            await Save(user,c with {Attempts=c.Attempts+1,Blocked=c.Attempts>=4?now.AddMinutes(15):default});
            await tx.CommitAsync();
            return false;
        }

        if(purpose=="register"){
            if(password is null || InputValidation.PasswordError(password,user.Email,user.UserName) is not null || !(await users.AddPasswordAsync(user,password)).Succeeded)return false;
            if(!(await users.ConfirmEmailAsync(user,await users.GenerateEmailConfirmationTokenAsync(user))).Succeeded)return false;

        }

        if(!(await users.RemoveAuthenticationTokenAsync(user,Store,Slot)).Succeeded)return false;
        await tx.CommitAsync();
        return true;
    }
}
