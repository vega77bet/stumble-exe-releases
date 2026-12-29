import mongoose, { Schema, Document } from "mongoose";

export interface IRedeemCode extends Document {
  Code: string;
  Gems: number;
  Skins: string[];
  Items: { Item: string; ItemType: string; Amount: number }[];
  MaxUses: number;
  Uses: number;
  RedeemedBy: string[];
  ExpiresAt?: Date;
  CreatedBy: string;
  CreatedAt: Date;
}

const RedeemCodeSchema = new Schema<IRedeemCode>({
  Code: { type: String, required: true, unique: true, uppercase: true, trim: true, minlength: 3, maxlength: 64 },
  Gems: { type: Number, min: 0, default: 0 },
  Skins: { type: [String], default: [] },
  Items: { type: [{ Item: String, ItemType: String, Amount: Number }], default: [] },
  MaxUses: { type: Number, min: 0, default: 0 },
  Uses: { type: Number, min: 0, default: 0 },
  RedeemedBy: { type: [String], default: [] },
  ExpiresAt: { type: Date },
  CreatedBy: { type: String, default: "admin" },
  CreatedAt: { type: Date, default: Date.now },
}, { collection: "RedeemCodes", versionKey: false });

RedeemCodeSchema.index({ Code: 1 }, { unique: true });
export const RedeemCode = mongoose.model<IRedeemCode>("RedeemCode", RedeemCodeSchema);
