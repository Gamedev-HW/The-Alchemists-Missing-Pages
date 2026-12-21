using System.Threading.Tasks;
using TMPro;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// The login screen: sign up or sign in with a username and password (Unity Authentication), load the player's
/// progress from the cloud (CloudProgress), then open the game scene.
/// The two buttons call OnSignUpClicked and OnSignInClicked (On Click, in the Inspector).
/// A player who leaves the password empty gets the fixed password below, so playtesters need only a username
/// (the assignment allows this). Anyone who knows such a username can sign in as that player.
/// </summary>
public class LoginScreen : MonoBehaviour
{
    [SerializeField] TMP_InputField usernameInput;
    [SerializeField] TMP_InputField passwordInput;
    [SerializeField] TMP_Text statusText;
    [SerializeField] CloudProgress cloudProgress;
    [SerializeField] string gameScene = "PotionLab";
    [Tooltip("Used when the password field is left empty. 8-30 characters with A-Z, a-z, a digit and a symbol.")]
    [SerializeField] string fixedPassword = "Potion#Lab2026";

    Task servicesReady;   // Unity Services start as soon as the screen opens
    bool busy;            // while a sign-in is on its way, another click does nothing

    void Awake()
    {
        servicesReady = UnityServices.InitializeAsync();
    }

    public async void OnSignUpClicked() => await Enter(true);

    public async void OnSignInClicked() => await Enter(false);

    async Task Enter(bool newPlayer)
    {
        if (busy) return;
        string username = usernameInput.text.Trim();
        string password = passwordInput.text;
        if (password.Length == 0) password = fixedPassword;   // username-only sign-in
        if (username.Length < 3 || password.Length < 8)
        {
            statusText.text = "Username: 3-20 characters (a-z, 0-9, . - @ _).\n" +
                              "Password: leave it empty, or 8-30 with A-Z, a-z, a digit and a symbol.";
            return;
        }

        busy = true;
        try
        {
            statusText.text = "Connecting...";
            await servicesReady;
            if (AuthenticationService.Instance.IsSignedIn) AuthenticationService.Instance.SignOut();

            statusText.text = newPlayer ? "Creating your account..." : "Signing in...";
            if (newPlayer) await AuthenticationService.Instance.SignUpWithUsernamePasswordAsync(username, password);
            else await AuthenticationService.Instance.SignInWithUsernamePasswordAsync(username, password);

            statusText.text = "Loading your progress...";
            await cloudProgress.LoadAsync(username);
            SceneManager.LoadScene(gameScene);
        }
        catch (AuthenticationException e) { statusText.text = e.Message; }   // taken username, wrong password...
        catch (RequestFailedException e) { statusText.text = e.Message; }    // server or network problem
        catch (System.Exception e) { statusText.text = e.Message; }          // anything else, e.g. project not linked
        finally { busy = false; }
    }
}
