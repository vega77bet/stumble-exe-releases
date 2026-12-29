import { Router } from "express";
import { ForService, ServiceType } from "../../Modules/Service";
import { Cryptography } from "../../Modules/Cryptography";
import { DashUser } from "../../Models/User";
import { RedeemCode } from "../../Models/RedeemCode";

const App = Router();
App.use(ForService(ServiceType.Public));

function auth(req: any) {
  const raw = req.headers["authorization"];
  if (!raw) return null;
  try {
    const parsed = JSON.parse(String(raw));
    if (!parsed.StumbleId || !parsed.Hash) return null;
    return parsed;
  } catch { return null; }
}

App.post("/redeem-code", async (req, res) => {
  const identity = auth(req);
  const code = String(req.body?.Code ?? req.body?.code ?? "").trim().toUpperCase();
  if (!identity || !code) return res.status(400).json({ error: "Invalid code request" });

  const user = await DashUser.findOne({ "User.StumbleId": identity.StumbleId }).maxTimeMS(3000);
  if (!user || !Cryptography.VerifyHash(identity.Hash, user.User)) return res.status(401).json({ error: "Invalid authentication" });

  const entry = await RedeemCode.findOne({ Code: code }).maxTimeMS(3000);
  if (!entry) return res.status(404).json({ error: "Code not found", code: "CODE_NOT_FOUND" });
  if (entry.ExpiresAt && entry.ExpiresAt.getTime() <= Date.now()) return res.status(410).json({ error: "Code expired", code: "CODE_EXPIRED" });
  const playerKey = String(user.User.Id);
  if (entry.RedeemedBy.includes(playerKey)) return res.status(409).json({ error: "Code already redeemed", code: "CODE_ALREADY_REDEEMED" });
  if (entry.MaxUses > 0 && entry.Uses >= entry.MaxUses) return res.status(409).json({ error: "Code usage limit reached", code: "CODE_LIMIT_REACHED" });

  user.User.Skins = Array.from(new Set([...(user.User.Skins ?? []), ...entry.Skins]));
  user.User.Inventory = user.User.Inventory ?? [];
  for (const item of entry.Items ?? []) {
    const found = user.User.Inventory.find((x: any) => x.Item === item.Item && x.ItemType === item.ItemType);
    if (found) found.Amount += Math.max(1, item.Amount || 1);
    else user.User.Inventory.push({ Item: item.Item, ItemType: item.ItemType, Amount: Math.max(1, item.Amount || 1) } as any);
  }
  if (entry.Gems > 0) {
    user.User.Balances = user.User.Balances ?? [];
    const balance = user.User.Balances.find((x: any) => x.Name === "gems");
    if (balance) balance.Amount = (balance.Amount ?? 0) + entry.Gems;
    else user.User.Balances.push({ Name: "gems", Amount: entry.Gems, LastGiven: new Date().toISOString(), MaxAmount: 2000000000, SecondsPerUnit: 0, SecondsSince: 0 } as any);
  }
  entry.RedeemedBy.push(playerKey);
  entry.Uses += 1;
  await Promise.all([user.save(), entry.save()]);
  return res.json({ ok: true, code, gems: entry.Gems, skins: entry.Skins, items: entry.Items });
});

export default { App, DefaultAPI: "/user" };
